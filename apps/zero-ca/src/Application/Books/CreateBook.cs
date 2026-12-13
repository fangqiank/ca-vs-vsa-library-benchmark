using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Books;

public sealed record CreateBookCommand(string Title, string Author, int Copies, decimal DailyLateFee);
public sealed class CreateBookHandler(IApplicationDbContext db)
{
    public async Task<Result<Guid>> Handle(CreateBookCommand request, CancellationToken cancellationToken)
    {
        if (Validate(request.Title, request.Author, request.Copies, request.DailyLateFee) is { } validationError)
        {
            return validationError;
        }

        var titleTaken = await db.Books
            .AnyAsync(b => b.Title.ToLower() == request.Title.ToLower(), cancellationToken);
        if (titleTaken)
        {
            return Error.Conflict(BookErrors.TitleNotUnique);
        }

        var book = new Book(Guid.NewGuid(), request.Title, request.Author, request.Copies, request.DailyLateFee);
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);
        return book.Id;
    }

    internal static Error? Validate(string title, string author, int copies, decimal dailyLateFee)
    {
        var errors = new List<(string, string)>();
        if (string.IsNullOrWhiteSpace(title)) errors.Add(("title", "title is required."));
        else if (title.Length > 200) errors.Add(("title", "title must be at most 200 characters."));
        if (string.IsNullOrWhiteSpace(author)) errors.Add(("author", "author is required."));
        else if (author.Length > 100) errors.Add(("author", "author must be at most 100 characters."));
        if (copies is < 1 or > 100) errors.Add(("copies", "copies must be between 1 and 100."));
        if (dailyLateFee <= 0 || dailyLateFee > 10) errors.Add(("dailyLateFee", "dailyLateFee must be greater than 0 and at most 10."));
        return errors.Count > 0 ? Error.Validation(errors) : null;
    }
}
