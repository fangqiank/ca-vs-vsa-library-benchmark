using CleanArch.Application;
using CleanArch.Application.Loans;
using CleanArch.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Wolverine;
using System.Text.Json.Serialization;
using Web.Api;
using Web.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LibraryDbContext>(o => o.UseInMemoryDatabase("Library-Ca"));
builder.Services.AddScoped<IApplicationDbContext, LibraryDbContext>();
builder.Services.AddWolverine(opts =>
{
    // EF AddDbContext internals are opaque to Wolverine codegen; allow
    // service location for the context types our handlers depend on
    opts.CodeGeneration.AlwaysUseServiceLocationFor<IApplicationDbContext>();
    opts.CodeGeneration.AlwaysUseServiceLocationFor<LibraryDbContext>();
    opts.ApplicationAssembly = typeof(BorrowHandler).Assembly; // handlers live in CleanArch.Application
});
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
