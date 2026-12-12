using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application;

public interface IApplicationDbContext
{
    DbSet<Room> Rooms { get; }
    DbSet<Member> Members { get; }
    DbSet<Booking> Bookings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
