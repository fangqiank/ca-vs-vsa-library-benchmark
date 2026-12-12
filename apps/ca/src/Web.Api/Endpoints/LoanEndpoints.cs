using CleanArch.Application.Loans;
using Wolverine;

namespace Web.Api.Endpoints;

public static class LoanEndpoints
{
    public static IEndpointRouteBuilder MapLoanEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("loans", async (BorrowRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var id = await bus.InvokeAsync<Guid>(new BorrowCommand(request.BookId, request.MemberId), ct);
            return Results.Ok(id);
        });

        app.MapGet("loans/{id:guid}", async (Guid id, IMessageBus bus, CancellationToken ct) =>
            Results.Ok(await bus.InvokeAsync<LoanResponse>(new GetLoanQuery(id), ct)));

        app.MapPost("loans/{id:guid}/return", async (Guid id, IMessageBus bus, CancellationToken ct) =>
        {
            await bus.InvokeAsync(new ReturnLoanCommand(id), ct);
            return Results.NoContent();
        });

        return app;
    }
}

public sealed record BorrowRequest(Guid BookId, Guid MemberId);
