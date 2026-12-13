using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Books;

public sealed record BookResponse(Guid Id, string Title, string Author, int Copies, decimal DailyLateFee, bool IsActive);

public static class BookMapper
{
    public static BookResponse ToResponse(this Book book) =>
        new(book.Id, book.Title, book.Author, book.Copies, book.DailyLateFee, book.IsActive);
}

public sealed record GetBookQuery(Guid BookId);
public sealed class GetBookHandler(IApplicationDbContext db)
{
    public async Task<Result<BookResponse>> Handle(GetBookQuery request, CancellationToken cancellationToken)
    {
        var book = await db.Books.FindAsync([request.BookId], cancellationToken);
        if (book is null)
        {
            return Error.NotFound(BookErrors.NotFound);
        }
        return book.ToResponse();
    }
}

public sealed record ListBooksQuery(int? MinCopies);
public sealed class ListBooksHandler(IApplicationDbContext db)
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
