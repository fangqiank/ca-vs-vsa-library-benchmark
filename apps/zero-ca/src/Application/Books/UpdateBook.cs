using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Books;

public sealed record UpdateBookCommand(Guid BookId, string Title, string Author, int Copies, decimal DailyLateFee);
public sealed class UpdateBookHandler(IApplicationDbContext db)
{
    public async Task<Result> Handle(UpdateBookCommand request, CancellationToken cancellationToken)
    {
        if (CreateBookHandler.Validate(request.Title, request.Author, request.Copies, request.DailyLateFee) is { } validationError)
        {
            return validationError;
        }

        var book = await db.Books.FindAsync([request.BookId], cancellationToken);
        if (book is null)
        {
            return Error.NotFound(BookErrors.NotFound);
        }

        var titleTaken = await db.Books
            .AnyAsync(b => b.Id != book.Id && b.Title.ToLower() == request.Title.ToLower(), cancellationToken);
        if (titleTaken)
        {
            return Error.Conflict(BookErrors.TitleNotUnique);
        }

        book.Update(request.Title, request.Author, request.Copies, request.DailyLateFee);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
