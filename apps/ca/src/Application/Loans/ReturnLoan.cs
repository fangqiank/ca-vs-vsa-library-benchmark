using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Loans;

public sealed record ReturnLoanCommand(Guid LoanId);
public sealed class ReturnLoanHandler(IApplicationDbContext db, TimeProvider timeProvider)
{
    public async Task Handle(ReturnLoanCommand request, CancellationToken cancellationToken)
    {
        var loan = await db.Loans.FindAsync([request.LoanId], cancellationToken)
                   ?? throw new NotFoundAppException(LoanErrors.NotFound);

        if (loan.Status == LoanStatus.Returned)
        {
            throw new ConflictAppException(LoanErrors.AlreadyReturned);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var fine = LendingPolicy.Fine(loan.DailyLateFee, loan.DueAt, now);
        loan.Return(now, fine);
        await db.SaveChangesAsync(cancellationToken);
    }
}
