using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Bookings;

public sealed class GetBookingsHandler(IApplicationDbContext db)
    : IRequestHandler<GetBookingsQuery, IReadOnlyList<BookingResponse>>
{
    public async Task<IReadOnlyList<BookingResponse>> Handle(GetBookingsQuery request, CancellationToken cancellationToken)
    {
        return await db.Bookings
            .Select(b => new BookingResponse(b.Id, b.RoomId, b.StartUtc, b.IsCancelled))
            .ToListAsync(cancellationToken);
    }
}
