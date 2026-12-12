using CleanArch.Application;
using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Infrastructure;

public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Booking> Bookings => Set<Booking>();
}
