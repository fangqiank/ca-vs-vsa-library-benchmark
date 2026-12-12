using CleanArch.Domain;
using MediatR;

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

public sealed record GetLoanQuery(Guid LoanId) : IRequest<LoanResponse>;

public sealed class GetLoanHandler(IApplicationDbContext db) : IRequestHandler<GetLoanQuery, LoanResponse>
{
    public async Task<LoanResponse> Handle(GetLoanQuery request, CancellationToken cancellationToken)
    {
        var loan = await db.Loans.FindAsync([request.LoanId], cancellationToken)
                   ?? throw new NotFoundAppException(LoanErrors.NotFound);
        return loan.ToResponse();
    }
}
