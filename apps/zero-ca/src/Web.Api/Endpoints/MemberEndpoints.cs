using CleanArch.Application.Loans;
using CleanArch.Application.Members;

namespace Web.Api.Endpoints;

public static class MemberEndpoints
{
    public static IEndpointRouteBuilder MapMemberEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("members", async (RegisterMemberRequest request, RegisterMemberHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new RegisterMemberCommand(request.Email, request.Name), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
        });

        app.MapGet("members/{id:guid}", async (Guid id, GetMemberHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new GetMemberQuery(id), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
        });

        app.MapGet("members/{id:guid}/loans", async (Guid id, GetMemberLoansHandler handler, CancellationToken ct) =>
        {
            var result = await handler.Handle(new GetMemberLoansQuery(id), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
        });

        return app;
    }
}

public sealed record RegisterMemberRequest(string Email, string Name);
