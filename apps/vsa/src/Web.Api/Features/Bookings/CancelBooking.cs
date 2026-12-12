using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Bookings;

public sealed record CancelBookingCommand(Guid BookingId) : IRequest;

public sealed class CancelBookingHandler(BookingDbContext db, TimeProvider timeProvider)
    : IRequestHandler<CancelBookingCommand>
{
    public async Task Handle(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FindAsync([request.BookingId], cancellationToken)
                      ?? throw new NotFoundAppException(BookingErrors.NotFound);

        if (booking.Status == BookingStatus.Cancelled)
        {
            throw new ConflictAppException(BookingErrors.AlreadyCancelled);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (booking.Start <= now)
        {
            throw new BusinessRuleAppException(BookingErrors.AlreadyStarted);
        }

        booking.Cancel(now);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public static class CancelBookingEndpoint
{
    public static IEndpointRouteBuilder MapCancelBooking(this IEndpointRouteBuilder app)
    {
        app.MapPost("bookings/{id:guid}/cancel", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new CancelBookingCommand(id), ct);
            return Results.NoContent();
        });
        return app;
    }
}
