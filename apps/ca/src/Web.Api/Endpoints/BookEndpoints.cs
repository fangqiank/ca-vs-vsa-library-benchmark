using CleanArch.Application.Books;
using MediatR;

namespace Web.Api.Endpoints;

public static class BookEndpoints
{
    public static IEndpointRouteBuilder MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("books", async (CreateBookRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(
                new CreateBookCommand(request.Title, request.Author, request.Copies, request.DailyLateFee), ct);
            return Results.Ok(id);
        });

        app.MapGet("books", async (int? minCopies, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListBooksQuery(minCopies), ct)));

        app.MapGet("books/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetBookQuery(id), ct)));

        app.MapPut("books/{id:guid}", async (Guid id, UpdateBookRequest request, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new UpdateBookCommand(id, request.Title, request.Author, request.Copies, request.DailyLateFee), ct);
            return Results.NoContent();
        });

        app.MapPost("books/{id:guid}/deactivate", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new DeactivateBookCommand(id), ct);
            return Results.NoContent();
        });

        return app;
    }
}

public sealed record CreateBookRequest(string Title, string Author, int Copies, decimal DailyLateFee);

public sealed record UpdateBookRequest(string Title, string Author, int Copies, decimal DailyLateFee);
