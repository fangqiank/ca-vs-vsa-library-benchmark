using CleanArch.Application;
using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Infrastructure;

public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Booking> Bookings => Set<Booking>();
}
