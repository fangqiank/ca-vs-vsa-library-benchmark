using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Rooms;

public sealed record UpdateRoomCommand(Guid RoomId, string Name, int Capacity, decimal HourlyRate) : IRequest;

public sealed class UpdateRoomHandler(BookingDbContext db) : IRequestHandler<UpdateRoomCommand>
{
    public async Task Handle(UpdateRoomCommand request, CancellationToken cancellationToken)
    {
        RoomValidations.Validate(request.Name, request.Capacity, request.HourlyRate);

        var room = await db.Rooms.FindAsync([request.RoomId], cancellationToken)
                   ?? throw new NotFoundAppException(RoomErrors.NotFound);

        var nameTaken = await db.Rooms
            .AnyAsync(r => r.Id != room.Id && r.Name.ToLower() == request.Name.ToLower(), cancellationToken);
        if (nameTaken)
        {
            throw new ConflictAppException(RoomErrors.NameNotUnique);
        }

        room.Update(request.Name, request.Capacity, request.HourlyRate);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public static class UpdateRoomEndpoint
{
    public static IEndpointRouteBuilder MapUpdateRoom(this IEndpointRouteBuilder app)
    {
        app.MapPut("rooms/{id:guid}", async (Guid id, UpdateRoomRequest request, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new UpdateRoomCommand(id, request.Name, request.Capacity, request.HourlyRate), ct);
            return Results.NoContent();
        });
        return app;
    }
}

public sealed record UpdateRoomRequest(string Name, int Capacity, decimal HourlyRate);
