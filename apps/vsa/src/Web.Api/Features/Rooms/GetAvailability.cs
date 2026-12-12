using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Rooms;

public sealed record SlotResponse(DateTime Start, DateTime End);

public sealed record AvailabilityResponse(Guid RoomId, DateOnly Date, IReadOnlyList<SlotResponse> FreeSlots);

public sealed record GetAvailabilityQuery(Guid RoomId, DateOnly Date) : IRequest<AvailabilityResponse>;

public sealed class GetAvailabilityHandler(BookingDbContext db) : IRequestHandler<GetAvailabilityQuery, AvailabilityResponse>
{
    public async Task<AvailabilityResponse> Handle(GetAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var room = await db.Rooms.FindAsync([request.RoomId], cancellationToken)
                   ?? throw new NotFoundAppException(RoomErrors.NotFound);

        if (!room.IsActive)
        {
            return new AvailabilityResponse(room.Id, request.Date, []);
        }

        var opens = request.Date.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);
        var closes = request.Date.ToDateTime(new TimeOnly(20, 0), DateTimeKind.Utc);

        var booked = await db.Bookings
            .Where(b => b.RoomId == room.Id && b.Status == BookingStatus.Confirmed)
            .ToListAsync(cancellationToken);

        var slots = new List<SlotResponse>();
        var cursor = opens;
        foreach (var b in booked.Where(b => b.Start < closes && b.End > opens).OrderBy(b => b.Start))
        {
            if (b.Start > cursor)
            {
                slots.Add(new SlotResponse(cursor, b.Start));
            }
            if (b.End > cursor)
            {
                cursor = b.End;
            }
        }
        if (cursor < closes)
        {
            slots.Add(new SlotResponse(cursor, closes));
        }

        return new AvailabilityResponse(room.Id, request.Date, slots);
    }
}

public static class GetAvailabilityEndpoint
{
    public static IEndpointRouteBuilder MapGetAvailability(this IEndpointRouteBuilder app)
    {
        app.MapGet("rooms/{id:guid}/availability", async (Guid id, DateOnly date, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetAvailabilityQuery(id, date), ct)));
        return app;
    }
}
