using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Books;

public sealed record DeactivateBookCommand(Guid BookId) : IRequest;

public sealed class DeactivateBookHandler(IApplicationDbContext db) : IRequestHandler<DeactivateBookCommand>
{
    public async Task Handle(DeactivateBookCommand request, CancellationToken cancellationToken)
    {
        var book = await db.Books.FindAsync([request.BookId], cancellationToken)
                   ?? throw new NotFoundAppException(BookErrors.NotFound);

        if (!book.IsActive)
        {
            throw new ConflictAppException(BookErrors.AlreadyInactive);
        }

        var hasActiveLoans = await db.Loans
            .AnyAsync(l => l.BookId == book.Id && l.Status == LoanStatus.Active, cancellationToken);
        if (hasActiveLoans)
        {
            throw new ConflictAppException(BookErrors.HasActiveLoans);
        }

        book.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
    }
}
