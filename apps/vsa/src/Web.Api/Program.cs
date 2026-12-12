using Microsoft.EntityFrameworkCore;
using Wolverine;
using System.Text.Json.Serialization;
using Web.Api;
using Web.Api.Features.Books;
using Web.Api.Features.Loans;
using Web.Api.Features.Members;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LibraryDbContext>(o => o.UseInMemoryDatabase("Library-Vsa"));
builder.Services.AddWolverine(opts =>
{
    // EF AddDbContext internals are opaque to Wolverine codegen
    opts.CodeGeneration.AlwaysUseServiceLocationFor<LibraryDbContext>();
    opts.ApplicationAssembly = typeof(Program).Assembly; // all handlers live in this single project
});
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();

app.MapCreateBook();
app.MapListBooks();
app.MapGetBook();
app.MapUpdateBook();
app.MapDeactivateBook();

app.MapRegisterMember();
app.MapGetMember();
app.MapGetMemberLoans();

app.MapBorrow();
app.MapGetLoan();
app.MapReturnLoan();

app.Run();

namespace Web.Api
{
    public partial class Program;
}
