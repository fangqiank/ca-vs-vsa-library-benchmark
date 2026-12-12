using MediatR;
using Microsoft.EntityFrameworkCore;
using Web.Api.Features.Loans;

namespace Web.Api.Features.Members;

public sealed record GetMemberLoansQuery(Guid MemberId) : IRequest<IReadOnlyList<LoanResponse>>;

public sealed class GetMemberLoansHandler(LibraryDbContext db)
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

public static class GetMemberLoansEndpoint
{
    public static IEndpointRouteBuilder MapGetMemberLoans(this IEndpointRouteBuilder app)
    {
        app.MapGet("members/{id:guid}/loans", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetMemberLoansQuery(id), ct)));
        return app;
    }
}
