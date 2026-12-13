using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Loans;

public sealed record ReturnLoanCommand(Guid LoanId);
public sealed class ReturnLoanHandler(LibraryDbContext db, TimeProvider timeProvider)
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

public static class ReturnLoanEndpoint
{
    public static IEndpointRouteBuilder MapReturnLoan(this IEndpointRouteBuilder app)
    {
        app.MapPost("loans/{id:guid}/return", async (Guid id, ReturnLoanHandler handler, CancellationToken ct) =>
        {
            await handler.Handle(new ReturnLoanCommand(id), ct);
            return Results.NoContent();
        });
        return app;
    }
}
