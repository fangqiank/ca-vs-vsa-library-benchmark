using CleanArch.Application.Books;

namespace Web.Api.Endpoints;

public static class BookEndpoints
{
    public static IEndpointRouteBuilder MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("books", async (CreateBookRequest request, CreateBookHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new CreateBookCommand(request.Title, request.Author, request.Copies, request.DailyLateFee), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
        });

        app.MapGet("books", async (int? minCopies, ListBooksHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.Handle(new ListBooksQuery(minCopies), ct)));

        app.MapGet("books/{id:guid}", async (Guid id, GetBookHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new GetBookQuery(id), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
        });

        app.MapPut("books/{id:guid}", async (Guid id, UpdateBookRequest request, UpdateBookHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new UpdateBookCommand(id, request.Title, request.Author, request.Copies, request.DailyLateFee), ct);
            return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
        });

        app.MapPost("books/{id:guid}/deactivate", async (Guid id, DeactivateBookHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new DeactivateBookCommand(id), ct);
            return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
        });

        return app;
    }
}

public sealed record CreateBookRequest(string Title, string Author, int Copies, decimal DailyLateFee);

public sealed record UpdateBookRequest(string Title, string Author, int Copies, decimal DailyLateFee);
