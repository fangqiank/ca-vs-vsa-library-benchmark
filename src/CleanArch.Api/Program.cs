using CleanArch.Application;
using CleanArch.Application.Bookings;
using CleanArch.Domain;
using CleanArch.Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BookingDbContext>(o => o.UseInMemoryDatabase("CleanArchDb"));
builder.Services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<BookingDbContext>());
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CancelBookingCommand).Assembly));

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

app.MapGet("/bookings", async (IMediator mediator, CancellationToken ct) =>
    Results.Ok(await mediator.Send(new GetBookingsQuery(), ct)));

app.MapPost("/bookings/{id:guid}/cancel", async (
    Guid id,
    IMediator mediator,
    CancellationToken ct) =>
{
    try
    {
        var ok = await mediator.Send(new CancelBookingCommand(id), ct);
        return ok ? Results.NoContent() : Results.NotFound();
    }
    catch (InvalidOperationException)
    {
        return Results.Conflict(new { error = "Booking is already cancelled." });
    }
});

app.Run();
