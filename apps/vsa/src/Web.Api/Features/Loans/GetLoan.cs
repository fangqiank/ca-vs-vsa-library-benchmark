using Wolverine;

namespace Web.Api.Features.Loans;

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
public sealed class GetLoanHandler(LibraryDbContext db)
{
    public async Task<LoanResponse> Handle(GetLoanQuery request, CancellationToken cancellationToken)
    {
        var loan = await db.Loans.FindAsync([request.LoanId], cancellationToken)
                   ?? throw new NotFoundAppException(LoanErrors.NotFound);
        return loan.ToResponse();
    }
}

public static class GetLoanEndpoint
{
    public static IEndpointRouteBuilder MapGetLoan(this IEndpointRouteBuilder app)
    {
        app.MapGet("loans/{id:guid}", async (Guid id, IMessageBus bus, CancellationToken ct) =>
            Results.Ok(await bus.InvokeAsync<LoanResponse>(new GetLoanQuery(id), ct)));
        return app;
    }
}
