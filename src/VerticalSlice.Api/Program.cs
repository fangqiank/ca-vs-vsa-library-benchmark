using VerticalSlice.Api.Common.Persistence;
using VerticalSlice.Api.Domain;
using VerticalSlice.Api.Features.Bookings;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BookingDbContext>(o => o.UseInMemoryDatabase("VerticalSliceDb"));
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

var app = builder.Build();

// Seed bookings so the endpoints are easy to exercise with curl.
const string SeedBookingId = "00000000-0000-0000-0000-000000000001";
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    if (!db.Bookings.Any())
    {
        db.Bookings.Add(new Booking(Guid.Parse(SeedBookingId), Guid.NewGuid(), DateTime.UtcNow.AddDays(1)));
        db.Bookings.Add(new Booking(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(2)));
        db.Bookings.Add(new Booking(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(3)));
        db.SaveChanges();
    }
}

app.MapGetBookings();
app.MapCancelBooking();

app.Run();
