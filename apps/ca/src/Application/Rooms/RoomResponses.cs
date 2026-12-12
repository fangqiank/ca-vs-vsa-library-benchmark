using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Rooms;

public sealed record RoomResponse(Guid Id, string Name, int Capacity, decimal HourlyRate, bool IsActive);

public static class RoomMapper
{
    public static RoomResponse ToResponse(this Room room) =>
        new(room.Id, room.Name, room.Capacity, room.HourlyRate, room.IsActive);
}

public sealed record GetRoomQuery(Guid RoomId) : IRequest<RoomResponse>;

public sealed class GetRoomHandler(IApplicationDbContext db) : IRequestHandler<GetRoomQuery, RoomResponse>
{
    public async Task<RoomResponse> Handle(GetRoomQuery request, CancellationToken cancellationToken)
    {
        var room = await db.Rooms.FindAsync([request.RoomId], cancellationToken)
                   ?? throw new NotFoundAppException(RoomErrors.NotFound);
        return room.ToResponse();
    }
}

public sealed record ListRoomsQuery(int? MinCapacity) : IRequest<IReadOnlyList<RoomResponse>>;

public sealed class ListRoomsHandler(IApplicationDbContext db) : IRequestHandler<ListRoomsQuery, IReadOnlyList<RoomResponse>>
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
