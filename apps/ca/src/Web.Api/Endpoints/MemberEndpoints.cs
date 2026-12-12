using CleanArch.Application.Members;
using MediatR;

namespace Web.Api.Endpoints;

public static class MemberEndpoints
{
    public static IEndpointRouteBuilder MapMemberEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("members", async (RegisterMemberRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(new RegisterMemberCommand(request.Email, request.Name), ct);
            return Results.Ok(id);
        });

        app.MapGet("members/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetMemberQuery(id), ct)));

        app.MapGet("members/{id:guid}/bookings", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetMemberBookingsQuery(id), ct)));

        return app;
    }
}

public sealed record RegisterMemberRequest(string Email, string Name);
