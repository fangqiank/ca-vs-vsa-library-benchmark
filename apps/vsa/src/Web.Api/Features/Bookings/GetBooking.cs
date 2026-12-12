using MediatR;

namespace Web.Api.Features.Bookings;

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

public sealed class GetBookingHandler(BookingDbContext db) : IRequestHandler<GetBookingQuery, BookingResponse>
{
    public async Task<BookingResponse> Handle(GetBookingQuery request, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FindAsync([request.BookingId], cancellationToken)
                      ?? throw new NotFoundAppException(BookingErrors.NotFound);
        return booking.ToResponse();
    }
}

public static class GetBookingEndpoint
{
    public static IEndpointRouteBuilder MapGetBooking(this IEndpointRouteBuilder app)
    {
        app.MapGet("bookings/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetBookingQuery(id), ct)));
        return app;
    }
}
