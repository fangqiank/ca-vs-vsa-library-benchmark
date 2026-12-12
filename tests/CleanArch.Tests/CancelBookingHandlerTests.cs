using CleanArch.Application;
using CleanArch.Application.Bookings;
using CleanArch.Domain;
using CleanArch.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Tests;

public class CancelBookingHandlerTests
{
    private static (IApplicationDbContext Db, CancelBookingHandler Handler) Create()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        IApplicationDbContext db = new BookingDbContext(options);
        return (db, new CancelBookingHandler(db));
    }

    private static async Task<Booking> SeedBookingAsync(IApplicationDbContext db, bool alreadyCancelled = false)
    {
        var booking = new Booking(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(1));
        if (alreadyCancelled)
        {
            booking.Cancel();
        }
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        return booking;
    }

    [Fact]
    public async Task Cancels_existing_booking()
    {
        var (db, handler) = Create();
        var booking = await SeedBookingAsync(db);

        var result = await handler.Handle(new CancelBookingCommand(booking.Id), CancellationToken.None);

        Assert.True(result);
        Assert.True(booking.IsCancelled);
    }

    [Fact]
    public async Task Unknown_booking_returns_false()
    {
        var (_, handler) = Create();

        var result = await handler.Handle(new CancelBookingCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task Already_cancelled_booking_throws()
    {
        var (db, handler) = Create();
        var booking = await SeedBookingAsync(db, alreadyCancelled: true);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(new CancelBookingCommand(booking.Id), CancellationToken.None));
    }
}
