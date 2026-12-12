using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Rooms;

public sealed record ListRoomsQuery(int? MinCapacity) : IRequest<IReadOnlyList<RoomResponse>>;

public sealed class ListRoomsHandler(BookingDbContext db) : IRequestHandler<ListRoomsQuery, IReadOnlyList<RoomResponse>>
{
    public async Task<IReadOnlyList<RoomResponse>> Handle(ListRoomsQuery request, CancellationToken cancellationToken)
    {
        var rooms = await db.Rooms
            .Where(r => r.IsActive)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        if (request.MinCapacity is { } min)
        {
            rooms = rooms.Where(r => r.Capacity >= min).ToList();
        }

        return rooms.Select(r => r.ToResponse()).ToList();
    }
}

public static class ListRoomsEndpoint
{
    public static IEndpointRouteBuilder MapListRooms(this IEndpointRouteBuilder app)
    {
        app.MapGet("rooms", async (int? minCapacity, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListRoomsQuery(minCapacity), ct)));
        return app;
    }
}
