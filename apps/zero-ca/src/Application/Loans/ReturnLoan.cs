using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Loans;

public sealed record ReturnLoanCommand(Guid LoanId);
public sealed class ReturnLoanHandler(IApplicationDbContext db, TimeProvider timeProvider)
{
    public async Task<Result> Handle(ReturnLoanCommand request, CancellationToken cancellationToken)
    {
        var loan = await db.Loans.FindAsync([request.LoanId], cancellationToken);
        if (loan is null)
        {
            return Error.NotFound(LoanErrors.NotFound);
        }

        if (loan.Status == LoanStatus.Returned)
        {
            return Error.Conflict(LoanErrors.AlreadyReturned);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var fine = LendingPolicy.Fine(loan.DailyLateFee, loan.DueAt, now);
        loan.Return(now, fine);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
