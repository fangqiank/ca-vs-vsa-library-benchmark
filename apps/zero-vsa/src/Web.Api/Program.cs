using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Web.Api;
using Web.Api.Features.Books;
using Web.Api.Features.Loans;
using Web.Api.Features.Members;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LibraryDbContext>(o => o.UseInMemoryDatabase("Library-ZeroVsa"));
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddProblemDetails();

// zero-library CQRS: every handler is registered explicitly
builder.Services.AddScoped<CreateBookHandler>();
builder.Services.AddScoped<ListBooksHandler>();
builder.Services.AddScoped<GetBookHandler>();
builder.Services.AddScoped<UpdateBookHandler>();
builder.Services.AddScoped<DeactivateBookHandler>();
builder.Services.AddScoped<RegisterMemberHandler>();
builder.Services.AddScoped<GetMemberHandler>();
builder.Services.AddScoped<GetMemberLoansHandler>();
builder.Services.AddScoped<BorrowHandler>();
builder.Services.AddScoped<GetLoanHandler>();
builder.Services.AddScoped<ReturnLoanHandler>();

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
