using Microsoft.EntityFrameworkCore;

namespace Web.Api.Common.Persistence;

public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options)
    : DbContext(options)
{
    public DbSet<Domain.Book> Books => Set<Domain.Book>();
    public DbSet<Domain.Member> Members => Set<Domain.Member>();
    public DbSet<Domain.Loan> Loans => Set<Domain.Loan>();
}
