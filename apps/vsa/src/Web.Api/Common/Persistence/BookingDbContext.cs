using Microsoft.EntityFrameworkCore;

namespace Web.Api.Common.Persistence;

public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options)
    : DbContext(options)
{
    public DbSet<Domain.Room> Rooms => Set<Domain.Room>();
    public DbSet<Domain.Member> Members => Set<Domain.Member>();
    public DbSet<Domain.Booking> Bookings => Set<Domain.Booking>();
}
