using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Books;

public sealed record ListBooksQuery(int? MinCopies) : IRequest<IReadOnlyList<BookResponse>>;

public sealed class ListBooksHandler(LibraryDbContext db) : IRequestHandler<ListBooksQuery, IReadOnlyList<BookResponse>>
{
    public async Task<IReadOnlyList<BookResponse>> Handle(ListBooksQuery request, CancellationToken cancellationToken)
    {
        var books = await db.Books
            .Where(b => b.IsActive)
            .OrderBy(b => b.Title)
            .ToListAsync(cancellationToken);

        if (request.MinCopies is { } min)
        {
            books = books.Where(b => b.Copies >= min).ToList();
        }

        return books.Select(b => b.ToResponse()).ToList();
    }
}

public static class ListBooksEndpoint
{
    public static IEndpointRouteBuilder MapListBooks(this IEndpointRouteBuilder app)
    {
        app.MapGet("books", async (int? minCopies, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListBooksQuery(minCopies), ct)));
        return app;
    }
}
