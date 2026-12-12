using CleanArch.Application.Rooms;
using MediatR;

namespace Web.Api.Endpoints;

public static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("rooms", async (CreateRoomRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(new CreateRoomCommand(request.Name, request.Capacity, request.HourlyRate), ct);
            return Results.Ok(id);
        });

        app.MapGet("rooms", async (int? minCapacity, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListRoomsQuery(minCapacity), ct)));

        app.MapGet("rooms/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetRoomQuery(id), ct)));

        app.MapPut("rooms/{id:guid}", async (Guid id, UpdateRoomRequest request, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new UpdateRoomCommand(id, request.Name, request.Capacity, request.HourlyRate), ct);
            return Results.NoContent();
        });

        app.MapPost("rooms/{id:guid}/deactivate", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new DeactivateRoomCommand(id), ct);
            return Results.NoContent();
        });

        app.MapGet("rooms/{id:guid}/availability", async (Guid id, DateOnly date, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetAvailabilityQuery(id, date), ct)));

        return app;
    }
}

public sealed record CreateRoomRequest(string Name, int Capacity, decimal HourlyRate);

public sealed record UpdateRoomRequest(string Name, int Capacity, decimal HourlyRate);
