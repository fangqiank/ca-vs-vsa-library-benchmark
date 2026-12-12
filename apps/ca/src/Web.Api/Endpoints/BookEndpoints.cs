using CleanArch.Application.Books;
using Wolverine;

namespace Web.Api.Endpoints;

public static class BookEndpoints
{
    public static IEndpointRouteBuilder MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("books", async (CreateBookRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var id = await bus.InvokeAsync<Guid>(new CreateBookCommand(request.Title, request.Author, request.Copies, request.DailyLateFee), ct);
            return Results.Ok(id);
        });

        app.MapGet("books", async (int? minCopies, IMessageBus bus, CancellationToken ct) =>
            Results.Ok(await bus.InvokeAsync<IReadOnlyList<BookResponse>>(new ListBooksQuery(minCopies), ct)));

        app.MapGet("books/{id:guid}", async (Guid id, IMessageBus bus, CancellationToken ct) =>
            Results.Ok(await bus.InvokeAsync<BookResponse>(new GetBookQuery(id), ct)));

        app.MapPut("books/{id:guid}", async (Guid id, UpdateBookRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            await bus.InvokeAsync(new UpdateBookCommand(id, request.Title, request.Author, request.Copies, request.DailyLateFee), ct);
            return Results.NoContent();
        });

        app.MapPost("books/{id:guid}/deactivate", async (Guid id, IMessageBus bus, CancellationToken ct) =>
        {
            await bus.InvokeAsync(new DeactivateBookCommand(id), ct);
            return Results.NoContent();
        });

        return app;
    }
}

public sealed record CreateBookRequest(string Title, string Author, int Copies, decimal DailyLateFee);

public sealed record UpdateBookRequest(string Title, string Author, int Copies, decimal DailyLateFee);
