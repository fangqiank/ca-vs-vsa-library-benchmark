using CleanArch.Application.Loans;
using CleanArch.Application.Members;
using Wolverine;

namespace Web.Api.Endpoints;

public static class MemberEndpoints
{
    public static IEndpointRouteBuilder MapMemberEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("members", async (RegisterMemberRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var id = await bus.InvokeAsync<Guid>(new RegisterMemberCommand(request.Email, request.Name), ct);
            return Results.Ok(id);
        });

        app.MapGet("members/{id:guid}", async (Guid id, IMessageBus bus, CancellationToken ct) =>
            Results.Ok(await bus.InvokeAsync<MemberResponse>(new GetMemberQuery(id), ct)));

        app.MapGet("members/{id:guid}/loans", async (Guid id, IMessageBus bus, CancellationToken ct) =>
            Results.Ok(await bus.InvokeAsync<IReadOnlyList<LoanResponse>>(new GetMemberLoansQuery(id), ct)));

        return app;
    }
}

public sealed record RegisterMemberRequest(string Email, string Name);
