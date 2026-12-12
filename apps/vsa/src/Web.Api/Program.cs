using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Web.Api;
using Web.Api.Features.Bookings;
using Web.Api.Features.Members;
using Web.Api.Features.Rooms;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BookingDbContext>(o => o.UseInMemoryDatabase("RoomBookings-Vsa"));
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();

app.MapCreateRoom();
app.MapListRooms();
app.MapGetRoom();
app.MapUpdateRoom();
app.MapDeactivateRoom();
app.MapGetAvailability();

app.MapRegisterMember();
app.MapGetMember();
app.MapGetMemberBookings();

app.MapCreateBooking();
app.MapGetBooking();
app.MapCancelBooking();

app.Run();

namespace Web.Api
{
    public partial class Program;
}
