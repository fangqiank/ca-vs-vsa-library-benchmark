using MediatR;
using VerticalSlice.Api.Common.Persistence;

namespace VerticalSlice.Api.Features.Bookings;

// Everything for this one feature lives in one file: command + handler + endpoint.
public sealed record CancelBookingCommand(Guid BookingId) : IRequest<bool>;

public sealed class CancelBookingHandler(BookingDbContext db)
    : IRequestHandler<CancelBookingCommand, bool>
{
    public async Task<bool> Handle(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FindAsync([request.BookingId], cancellationToken);
        if (booking is null)
        {
            return false;
        }

        booking.Cancel();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public static class CancelBookingEndpoint
{
    public static IEndpointRouteBuilder MapCancelBooking(this IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings/{id:guid}/cancel", async (
            Guid id,
            IMediator mediator,
            CancellationToken ct) =>
        {
            try
            {
                var ok = await mediator.Send(new CancelBookingCommand(id), ct);
                return ok ? Results.NoContent() : Results.NotFound();
            }
            catch (InvalidOperationException)
            {
                return Results.Conflict(new { error = "Booking is already cancelled." });
            }
        });

        return app;
    }
}
