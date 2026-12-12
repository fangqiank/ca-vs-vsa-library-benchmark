using Wolverine;

namespace Web.Api.Features.Books;

public sealed record BookResponse(Guid Id, string Title, string Author, int Copies, decimal DailyLateFee, bool IsActive);

public static class BookMapper
{
    public static BookResponse ToResponse(this Book book) =>
        new(book.Id, book.Title, book.Author, book.Copies, book.DailyLateFee, book.IsActive);
}

public sealed record GetBookQuery(Guid BookId);
public sealed class GetBookHandler(LibraryDbContext db)
{
    public async Task<BookResponse> Handle(GetBookQuery request, CancellationToken cancellationToken)
    {
        var book = await db.Books.FindAsync([request.BookId], cancellationToken)
                   ?? throw new NotFoundAppException(BookErrors.NotFound);
        return book.ToResponse();
    }
}

public static class GetBookEndpoint
{
    public static IEndpointRouteBuilder MapGetBook(this IEndpointRouteBuilder app)
    {
        app.MapGet("books/{id:guid}", async (Guid id, IMessageBus bus, CancellationToken ct) =>
            Results.Ok(await bus.InvokeAsync<BookResponse>(new GetBookQuery(id), ct)));
        return app;
    }
}
