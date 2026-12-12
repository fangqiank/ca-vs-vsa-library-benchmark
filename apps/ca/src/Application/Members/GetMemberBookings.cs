using CleanArch.Application.Bookings;
using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Members;

public sealed record GetMemberBookingsQuery(Guid MemberId) : IRequest<IReadOnlyList<BookingResponse>>;

public sealed class GetMemberBookingsHandler(IApplicationDbContext db)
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
