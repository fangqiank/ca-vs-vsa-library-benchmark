using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Books;

public sealed record DeactivateBookCommand(Guid BookId);
public sealed class DeactivateBookHandler(IApplicationDbContext db)
{
    public async Task<Result> Handle(DeactivateBookCommand request, CancellationToken cancellationToken)
    {
        var book = await db.Books.FindAsync([request.BookId], cancellationToken);
        if (book is null)
        {
            return Error.NotFound(BookErrors.NotFound);
        }

        if (!book.IsActive)
        {
            return Error.Conflict(BookErrors.AlreadyInactive);
        }

        var hasActiveLoans = await db.Loans
            .AnyAsync(l => l.BookId == book.Id && l.Status == LoanStatus.Active, cancellationToken);
        if (hasActiveLoans)
        {
            return Error.Conflict(BookErrors.HasActiveLoans);
        }

        book.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
