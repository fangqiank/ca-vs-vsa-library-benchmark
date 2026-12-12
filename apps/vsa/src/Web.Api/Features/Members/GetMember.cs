using MediatR;

namespace Web.Api.Features.Members;

public sealed record MemberResponse(Guid Id, string Email, string Name);

public static class MemberMapper
{
    public static MemberResponse ToResponse(this Member member) => new(member.Id, member.Email, member.Name);
}

public sealed record GetMemberQuery(Guid MemberId) : IRequest<MemberResponse>;

public sealed class GetMemberHandler(LibraryDbContext db) : IRequestHandler<GetMemberQuery, MemberResponse>
{
    public async Task<MemberResponse> Handle(GetMemberQuery request, CancellationToken cancellationToken)
    {
        var member = await db.Members.FindAsync([request.MemberId], cancellationToken)
                     ?? throw new NotFoundAppException(MemberErrors.NotFound);
        return member.ToResponse();
    }
}

public static class GetMemberEndpoint
{
    public static IEndpointRouteBuilder MapGetMember(this IEndpointRouteBuilder app)
    {
        app.MapGet("members/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetMemberQuery(id), ct)));
        return app;
    }
}
