using CleanArch.Application.Loans;
using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Members;

public sealed record GetMemberLoansQuery(Guid MemberId) : IRequest<IReadOnlyList<LoanResponse>>;

public sealed class GetMemberLoansHandler(IApplicationDbContext db)
    : IRequestHandler<GetMemberLoansQuery, IReadOnlyList<LoanResponse>>
{
    public async Task<IReadOnlyList<LoanResponse>> Handle(GetMemberLoansQuery request, CancellationToken cancellationToken)
    {
        _ = await db.Members.FindAsync([request.MemberId], cancellationToken)
            ?? throw new NotFoundAppException(MemberErrors.NotFound);

        var loans = await db.Loans
            .Where(l => l.MemberId == request.MemberId)
            .OrderBy(l => l.BorrowedAt)
            .ToListAsync(cancellationToken);

        return loans.Select(l => l.ToResponse()).ToList();
    }
}
