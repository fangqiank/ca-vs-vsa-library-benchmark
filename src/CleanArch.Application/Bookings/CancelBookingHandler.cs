using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Bookings;

public sealed class CancelBookingHandler(IApplicationDbContext db)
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
