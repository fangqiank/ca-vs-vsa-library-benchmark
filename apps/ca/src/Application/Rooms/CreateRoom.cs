using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Rooms;

public sealed record CreateRoomCommand(string Name, int Capacity, decimal HourlyRate) : IRequest<Guid>;

public sealed class CreateRoomHandler(IApplicationDbContext db) : IRequestHandler<CreateRoomCommand, Guid>
{
    public async Task<Guid> Handle(CreateRoomCommand request, CancellationToken cancellationToken)
    {
        Validate(request.Name, request.Capacity, request.HourlyRate);

        var nameTaken = await db.Rooms
            .AnyAsync(r => r.Name.ToLower() == request.Name.ToLower(), cancellationToken);
        if (nameTaken)
        {
            throw new ConflictAppException(RoomErrors.NameNotUnique);
        }

        var room = new Room(Guid.NewGuid(), request.Name, request.Capacity, request.HourlyRate);
        db.Rooms.Add(room);
        await db.SaveChangesAsync(cancellationToken);
        return room.Id;
    }

    internal static void Validate(string name, int capacity, decimal hourlyRate)
    {
        var errors = new List<(string, string)>();
        if (string.IsNullOrWhiteSpace(name)) errors.Add(("name", "name is required."));
        else if (name.Length > 100) errors.Add(("name", "name must be at most 100 characters."));
        if (capacity is < 1 or > 50) errors.Add(("capacity", "capacity must be between 1 and 50."));
        if (hourlyRate <= 0 || hourlyRate > 1000) errors.Add(("hourlyRate", "hourlyRate must be greater than 0 and at most 1000."));
        if (errors.Count > 0) throw new ValidationAppException(errors);
    }
}
