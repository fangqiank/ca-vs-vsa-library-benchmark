using MediatR;
using Microsoft.EntityFrameworkCore;
using Web.Api.Features.Bookings;

namespace Web.Api.Features.Members;

public sealed record GetMemberBookingsQuery(Guid MemberId) : IRequest<IReadOnlyList<BookingResponse>>;

public sealed class GetMemberBookingsHandler(BookingDbContext db)
    : IRequestHandler<GetMemberBookingsQuery, IReadOnlyList<BookingResponse>>
{
    public async Task<IReadOnlyList<BookingResponse>> Handle(GetMemberBookingsQuery request, CancellationToken cancellationToken)
    {
        _ = await db.Members.FindAsync([request.MemberId], cancellationToken)
            ?? throw new NotFoundAppException(MemberErrors.NotFound);

        var bookings = await db.Bookings
            .Where(b => b.MemberId == request.MemberId)
            .OrderBy(b => b.Start)
            .ToListAsync(cancellationToken);

        return bookings.Select(b => b.ToResponse()).ToList();
    }
}

public static class GetMemberBookingsEndpoint
{
    public static IEndpointRouteBuilder MapGetMemberBookings(this IEndpointRouteBuilder app)
    {
        app.MapGet("members/{id:guid}/bookings", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetMemberBookingsQuery(id), ct)));
        return app;
    }
}
