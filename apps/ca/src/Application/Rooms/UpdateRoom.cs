using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Rooms;

public sealed record UpdateRoomCommand(Guid RoomId, string Name, int Capacity, decimal HourlyRate) : IRequest;

public sealed class UpdateRoomHandler(IApplicationDbContext db) : IRequestHandler<UpdateRoomCommand>
{
    public async Task Handle(UpdateRoomCommand request, CancellationToken cancellationToken)
    {
        CreateRoomHandler.Validate(request.Name, request.Capacity, request.HourlyRate);

        var room = await db.Rooms.FindAsync([request.RoomId], cancellationToken)
                   ?? throw new NotFoundAppException(RoomErrors.NotFound);

        var nameTaken = await db.Rooms
            .AnyAsync(r => r.Id != room.Id && r.Name.ToLower() == request.Name.ToLower(), cancellationToken);
        if (nameTaken)
        {
            throw new ConflictAppException(RoomErrors.NameNotUnique);
        }

        room.Update(request.Name, request.Capacity, request.HourlyRate);
        await db.SaveChangesAsync(cancellationToken);
    }
}
