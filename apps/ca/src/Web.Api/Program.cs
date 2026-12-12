using CleanArch.Application;
using CleanArch.Application.Loans;
using CleanArch.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Web.Api;
using Web.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LibraryDbContext>(o => o.UseInMemoryDatabase("Library-Ca"));
builder.Services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<LibraryDbContext>());
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(BorrowHandler).Assembly));
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();

app.MapBookEndpoints();
app.MapMemberEndpoints();
app.MapLoanEndpoints();

app.Run();

namespace Web.Api
{
    public partial class Program;
}
