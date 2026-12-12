using MediatR;
using Microsoft.EntityFrameworkCore;
using VerticalSlice.Api.Common.Persistence;

namespace VerticalSlice.Api.Features.Bookings;

// Query side of CQRS for this feature area: query + response + handler + endpoint in one file.
public sealed record GetBookingsQuery : IRequest<IReadOnlyList<BookingResponse>>;

public sealed record BookingResponse(Guid Id, Guid RoomId, DateTime StartUtc, bool IsCancelled);

public sealed class GetBookingsHandler(BookingDbContext db)
    : IRequestHandler<GetBookingsQuery, IReadOnlyList<BookingResponse>>
{
    public async Task<IReadOnlyList<BookingResponse>> Handle(GetBookingsQuery request, CancellationToken cancellationToken)
    {
        List<BookingResponse> bookings = await db.Bookings
            .Select(b => new BookingResponse(b.Id, b.RoomId, b.StartUtc, b.IsCancelled))
            .ToListAsync(cancellationToken);
        return bookings;
    }
}

public static class GetBookingsEndpoint
{
    public static IEndpointRouteBuilder MapGetBookings(this IEndpointRouteBuilder app)
    {
        app.MapGet("/bookings", async (IMediator mediator, CancellationToken ct)
            => Results.Ok(await mediator.Send(new GetBookingsQuery(), ct)));

        return app;
    }
}
