using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Bookings;

public sealed record CancelBookingCommand(Guid BookingId) : IRequest;

public sealed class CancelBookingHandler(IApplicationDbContext db, TimeProvider timeProvider)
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
