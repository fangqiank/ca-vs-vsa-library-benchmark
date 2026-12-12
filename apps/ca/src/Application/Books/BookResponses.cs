using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Books;

public sealed record BookResponse(Guid Id, string Title, string Author, int Copies, decimal DailyLateFee, bool IsActive);

public static class BookMapper
{
    public static BookResponse ToResponse(this Book book) =>
        new(book.Id, book.Title, book.Author, book.Copies, book.DailyLateFee, book.IsActive);
}

public sealed record GetBookQuery(Guid BookId) : IRequest<BookResponse>;

public sealed class GetBookHandler(IApplicationDbContext db) : IRequestHandler<GetBookQuery, BookResponse>
{
    public async Task<BookResponse> Handle(GetBookQuery request, CancellationToken cancellationToken)
    {
        var book = await db.Books.FindAsync([request.BookId], cancellationToken)
                   ?? throw new NotFoundAppException(BookErrors.NotFound);
        return book.ToResponse();
    }
}

public sealed record ListBooksQuery(int? MinCopies) : IRequest<IReadOnlyList<BookResponse>>;

public sealed class ListBooksHandler(IApplicationDbContext db) : IRequestHandler<ListBooksQuery, IReadOnlyList<BookResponse>>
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
