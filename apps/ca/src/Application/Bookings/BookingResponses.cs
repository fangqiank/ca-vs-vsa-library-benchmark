using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Bookings;

public sealed record BookingResponse(
    Guid Id,
    Guid RoomId,
    Guid MemberId,
    DateTime Start,
    DateTime End,
    int Attendees,
    BookingStatus Status,
    decimal TotalPrice,
    DateTime CreatedAt,
    DateTime? CancelledAt);

public static class BookingMapper
{
    public static BookingResponse ToResponse(this Booking booking) =>
        new(booking.Id, booking.RoomId, booking.MemberId, booking.Start, booking.End,
            booking.Attendees, booking.Status, booking.TotalPrice, booking.CreatedAt, booking.CancelledAt);
}

public sealed record GetBookingQuery(Guid BookingId) : IRequest<BookingResponse>;

public sealed class GetBookingHandler(IApplicationDbContext db) : IRequestHandler<GetBookingQuery, BookingResponse>
{
    public async Task<BookingResponse> Handle(GetBookingQuery request, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FindAsync([request.BookingId], cancellationToken)
                      ?? throw new NotFoundAppException(BookingErrors.NotFound);
        return booking.ToResponse();
    }
}
