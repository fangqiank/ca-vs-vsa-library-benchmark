using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Rooms;

public sealed record RoomResponse(Guid Id, string Name, int Capacity, decimal HourlyRate, bool IsActive);

public static class RoomMapper
{
    public static RoomResponse ToResponse(this Room room) =>
        new(room.Id, room.Name, room.Capacity, room.HourlyRate, room.IsActive);
}

public sealed record GetRoomQuery(Guid RoomId) : IRequest<RoomResponse>;

public sealed class GetRoomHandler(BookingDbContext db) : IRequestHandler<GetRoomQuery, RoomResponse>
{
    public async Task<RoomResponse> Handle(GetRoomQuery request, CancellationToken cancellationToken)
    {
        var room = await db.Rooms.FindAsync([request.RoomId], cancellationToken)
                   ?? throw new NotFoundAppException(RoomErrors.NotFound);
        return room.ToResponse();
    }
}

public static class GetRoomEndpoint
{
    public static IEndpointRouteBuilder MapGetRoom(this IEndpointRouteBuilder app)
    {
        app.MapGet("rooms/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetRoomQuery(id), ct)));
        return app;
    }
}
