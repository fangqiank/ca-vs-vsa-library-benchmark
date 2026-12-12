using MediatR;

namespace CleanArch.Application.Bookings;

public sealed record GetBookingsQuery : IRequest<IReadOnlyList<BookingResponse>>;

public sealed record BookingResponse(Guid Id, Guid RoomId, DateTime StartUtc, bool IsCancelled);
