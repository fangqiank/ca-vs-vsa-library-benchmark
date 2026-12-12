using CleanArch.Application;
using CleanArch.Application.Bookings;
using CleanArch.Domain;
using CleanArch.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Tests;

public class GetBookingsHandlerTests
{
    private static (IApplicationDbContext Db, GetBookingsHandler Handler) Create()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        IApplicationDbContext db = new BookingDbContext(options);
        return (db, new GetBookingsHandler(db));
    }

    [Fact]
    public async Task Returns_all_bookings_mapped_to_response()
    {
        var (db, handler) = Create();
        var start = DateTime.UtcNow.AddDays(1);
        db.Bookings.Add(new Booking(Guid.NewGuid(), Guid.NewGuid(), start));
        db.Bookings.Add(new Booking(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(2)));
        await db.SaveChangesAsync();

        var result = await handler.Handle(new GetBookingsQuery(), CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, b => b.StartUtc == start && !b.IsCancelled);
    }

    [Fact]
    public async Task Returns_empty_list_when_no_bookings()
    {
        var (_, handler) = Create();

        var result = await handler.Handle(new GetBookingsQuery(), CancellationToken.None);

        Assert.Empty(result);
    }
}
