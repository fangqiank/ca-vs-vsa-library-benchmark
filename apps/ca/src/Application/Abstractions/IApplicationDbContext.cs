using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application;

public interface IApplicationDbContext
{
    DbSet<Book> Books { get; }
    DbSet<Member> Members { get; }
    DbSet<Loan> Loans { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
