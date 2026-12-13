using CleanArch.Application.Books;
using CleanArch.Application.Members;
using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Loans;

public sealed record BorrowCommand(Guid BookId, Guid MemberId);
public sealed class BorrowHandler(IApplicationDbContext db, TimeProvider timeProvider)
{
    public async Task<Result<Guid>> Handle(BorrowCommand request, CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (request.BookId == Guid.Empty) errors.Add(("bookId", "bookId is required."));
        if (request.MemberId == Guid.Empty) errors.Add(("memberId", "memberId is required."));
        if (errors.Count > 0)
        {
            return Error.Validation(errors);
        }

        var book = await db.Books.FindAsync([request.BookId], cancellationToken);
        if (book is null)
        {
            return Error.NotFound(BookErrors.NotFound);
        }

        var member = await db.Members.FindAsync([request.MemberId], cancellationToken);
        if (member is null)
        {
            return Error.NotFound(MemberErrors.NotFound);
        }

        if (!book.IsActive)
        {
            return Error.Rule(LoanErrors.BookInactive);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var activeForBook = await db.Loans
            .CountAsync(l => l.BookId == book.Id && l.Status == LoanStatus.Active, cancellationToken);
        if (LendingPolicy.ExceedsCopies(activeForBook, book.Copies))
        {
            return Error.Conflict(LoanErrors.NoCopiesAvailable);
        }

        var activeForMember = await db.Loans
            .CountAsync(l => l.MemberId == request.MemberId && l.Status == LoanStatus.Active, cancellationToken);
        if (activeForMember >= LendingPolicy.MaxActiveLoansPerMember)
        {
            return Error.Conflict(LoanErrors.BorrowLimitExceeded);
        }

        var loan = new Loan(
            Guid.NewGuid(), book.Id, request.MemberId, now,
            now.AddDays(LendingPolicy.StandardLoanPeriodDays), book.DailyLateFee);
        db.Loans.Add(loan);
        await db.SaveChangesAsync(cancellationToken);
        return loan.Id;
    }
}
