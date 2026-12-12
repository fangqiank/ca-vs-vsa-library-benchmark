using MediatR;
using Microsoft.EntityFrameworkCore;
using Web.Api.Features.Members;
using Web.Api.Features.Rooms;

namespace Web.Api.Features.Bookings;

public sealed record CreateBookingCommand(Guid RoomId, Guid MemberId, DateTime Start, DateTime End, int Attendees)
    : IRequest<Guid>;

public sealed class CreateBookingHandler(BookingDbContext db, TimeProvider timeProvider)
    : IRequestHandler<CreateBookingCommand, Guid>
{
    public async Task<Guid> Handle(CreateBookingCommand request, CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (request.RoomId == Guid.Empty) errors.Add(("roomId", "roomId is required."));
        if (request.MemberId == Guid.Empty) errors.Add(("memberId", "memberId is required."));
        if (request.Attendees < 1) errors.Add(("attendees", "attendees must be at least 1."));
        errors.AddRange(BookingPolicy.ValidateSlot(request.Start, request.End));
        if (errors.Count > 0)
        {
            throw new ValidationAppException(errors);
        }

        var room = await db.Rooms.FindAsync([request.RoomId], cancellationToken)
                   ?? throw new NotFoundAppException(RoomErrors.NotFound);
        _ = await db.Members.FindAsync([request.MemberId], cancellationToken)
            ?? throw new NotFoundAppException(MemberErrors.NotFound);

        if (!room.IsActive)
        {
            throw new BusinessRuleAppException(BookingErrors.RoomInactive);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (request.Start <= now)
        {
            throw new BusinessRuleAppException(BookingErrors.StartInPast);
        }

        if (request.Attendees > room.Capacity)
        {
            throw new BusinessRuleAppException(BookingErrors.CapacityExceeded);
        }

        var confirmed = await db.Bookings
            .Where(b => b.RoomId == room.Id && b.Status == BookingStatus.Confirmed)
            .ToListAsync(cancellationToken);
        if (BookingPolicy.ConflictsWith(confirmed, request.Start, request.End))
        {
            throw new ConflictAppException(BookingErrors.Overlap);
        }

        var price = BookingPolicy.Price(room.HourlyRate, request.Start, request.End);
        var booking = new Booking(Guid.NewGuid(), room.Id, request.MemberId, request.Start, request.End,
            request.Attendees, price, now);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(cancellationToken);
        return booking.Id;
    }
}

public static class CreateBookingEndpoint
{
    public static IEndpointRouteBuilder MapCreateBooking(this IEndpointRouteBuilder app)
    {
        app.MapPost("bookings", async (CreateBookingRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(
                new CreateBookingCommand(request.RoomId, request.MemberId, request.Start, request.End, request.Attendees), ct);
            return Results.Ok(id);
        });
        return app;
    }
}

public sealed record CreateBookingRequest(Guid RoomId, Guid MemberId, DateTime Start, DateTime End, int Attendees);
