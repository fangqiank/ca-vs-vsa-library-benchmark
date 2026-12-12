using MediatR;

namespace CleanArch.Application.Bookings;

public sealed record CancelBookingCommand(Guid BookingId) : IRequest<bool>;
