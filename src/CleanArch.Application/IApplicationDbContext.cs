using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application;

/// <summary>
/// Abstraction over persistence so Application does not depend on Infrastructure.
/// (Kept intentionally: reproducing the classic Clean Architecture setup the benchmark compares against.)
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Booking> Bookings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
