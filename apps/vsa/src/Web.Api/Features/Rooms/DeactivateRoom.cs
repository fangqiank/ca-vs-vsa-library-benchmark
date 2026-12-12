using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Rooms;

public sealed record DeactivateRoomCommand(Guid RoomId) : IRequest;

public sealed class DeactivateRoomHandler(BookingDbContext db, TimeProvider timeProvider)
    : IRequestHandler<DeactivateRoomCommand>
{
    public async Task Handle(DeactivateRoomCommand request, CancellationToken cancellationToken)
    {
        var room = await db.Rooms.FindAsync([request.RoomId], cancellationToken)
                   ?? throw new NotFoundAppException(RoomErrors.NotFound);

        if (!room.IsActive)
        {
            throw new ConflictAppException(RoomErrors.AlreadyInactive);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var hasUpcoming = await db.Bookings
            .AnyAsync(b => b.RoomId == room.Id && b.Status == BookingStatus.Confirmed && b.End > now, cancellationToken);
        if (hasUpcoming)
        {
            throw new ConflictAppException(RoomErrors.HasUpcomingBookings);
        }

        room.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
    }
}

public static class DeactivateRoomEndpoint
{
    public static IEndpointRouteBuilder MapDeactivateRoom(this IEndpointRouteBuilder app)
    {
        app.MapPost("rooms/{id:guid}/deactivate", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new DeactivateRoomCommand(id), ct);
            return Results.NoContent();
        });
        return app;
    }
}
