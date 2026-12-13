using CleanArch.Application.Loans;
using CleanArch.Domain;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Members;

public sealed record GetMemberLoansQuery(Guid MemberId);
public sealed class GetMemberLoansHandler(IApplicationDbContext db)
{
    public async Task<Result<IReadOnlyList<LoanResponse>>> Handle(GetMemberLoansQuery request, CancellationToken cancellationToken)
    {
        var member = await db.Members.FindAsync([request.MemberId], cancellationToken);
        if (member is null)
        {
            return Error.NotFound(MemberErrors.NotFound);
        }

        var loans = await db.Loans
            .Where(l => l.MemberId == request.MemberId)
            .OrderBy(l => l.BorrowedAt)
            .ToListAsync(cancellationToken);

        return loans.Select(l => l.ToResponse()).ToList();
    }
}
