using CleanArch.Application;
using CleanArch.Application.Bookings;
using CleanArch.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Web.Api;
using Web.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BookingDbContext>(o => o.UseInMemoryDatabase("RoomBookings-Ca"));
builder.Services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<BookingDbContext>());
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateBookingHandler).Assembly));
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();

app.MapRoomEndpoints();
app.MapMemberEndpoints();
app.MapBookingEndpoints();

app.Run();

namespace Web.Api
{
    public partial class Program;
}
