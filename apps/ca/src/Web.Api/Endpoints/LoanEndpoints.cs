using CleanArch.Application.Loans;
using MediatR;

namespace Web.Api.Endpoints;

public static class LoanEndpoints
{
    public static IEndpointRouteBuilder MapLoanEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("loans", async (BorrowRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(new BorrowCommand(request.BookId, request.MemberId), ct);
            return Results.Ok(id);
        });

        app.MapGet("loans/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetLoanQuery(id), ct)));

        app.MapPost("loans/{id:guid}/return", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new ReturnLoanCommand(id), ct);
            return Results.NoContent();
        });

        return app;
    }
}

public sealed record BorrowRequest(Guid BookId, Guid MemberId);
