using CleanArch.Application.Bookings;
using MediatR;

namespace Web.Api.Endpoints;

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("bookings", async (CreateBookingRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(
                new CreateBookingCommand(request.RoomId, request.MemberId, request.Start, request.End, request.Attendees), ct);
            return Results.Ok(id);
        });

        app.MapGet("bookings/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetBookingQuery(id), ct)));

        app.MapPost("bookings/{id:guid}/cancel", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new CancelBookingCommand(id), ct);
            return Results.NoContent();
        });

        return app;
    }
}

public sealed record CreateBookingRequest(Guid RoomId, Guid MemberId, DateTime Start, DateTime End, int Attendees);
