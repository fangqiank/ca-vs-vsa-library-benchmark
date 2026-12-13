using CleanArch.Domain;

namespace CleanArch.Application.Loans;

public sealed record LoanResponse(
    Guid Id,
    Guid BookId,
    Guid MemberId,
    DateTime BorrowedAt,
    DateTime DueAt,
    DateTime? ReturnedAt,
    LoanStatus Status,
    decimal Fine);

public static class LoanMapper
{
    public static LoanResponse ToResponse(this Loan loan) =>
        new(loan.Id, loan.BookId, loan.MemberId, loan.BorrowedAt, loan.DueAt, loan.ReturnedAt, loan.Status, loan.Fine);
}

public sealed record GetLoanQuery(Guid LoanId);
public sealed class GetLoanHandler(IApplicationDbContext db)
{
    public async Task<Result<LoanResponse>> Handle(GetLoanQuery request, CancellationToken cancellationToken)
    {
        var loan = await db.Loans.FindAsync([request.LoanId], cancellationToken);
        if (loan is null)
        {
            return Error.NotFound(LoanErrors.NotFound);
        }
        return loan.ToResponse();
    }
}
