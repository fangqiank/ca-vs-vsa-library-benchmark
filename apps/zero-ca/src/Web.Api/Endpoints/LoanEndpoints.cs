using CleanArch.Application.Loans;

namespace Web.Api.Endpoints;

public static class LoanEndpoints
{
    public static IEndpointRouteBuilder MapLoanEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("loans", async (BorrowRequest request, BorrowHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new BorrowCommand(request.BookId, request.MemberId), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
        });

        app.MapGet("loans/{id:guid}", async (Guid id, GetLoanHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new GetLoanQuery(id), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
        });

        app.MapPost("loans/{id:guid}/return", async (Guid id, ReturnLoanHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new ReturnLoanCommand(id), ct);
            return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
        });

        return app;
    }
}

public sealed record BorrowRequest(Guid BookId, Guid MemberId);
