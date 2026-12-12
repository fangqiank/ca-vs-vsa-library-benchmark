using CleanArch.Domain;

namespace CleanArch.Application.Members;

public sealed record MemberResponse(Guid Id, string Email, string Name);

public static class MemberMapper
{
    public static MemberResponse ToResponse(this Member member) => new(member.Id, member.Email, member.Name);
}

public sealed record GetMemberQuery(Guid MemberId);
public sealed class GetMemberHandler(IApplicationDbContext db)
{
    public async Task<MemberResponse> Handle(GetMemberQuery request, CancellationToken cancellationToken)
    {
        var member = await db.Members.FindAsync([request.MemberId], cancellationToken)
                     ?? throw new NotFoundAppException(MemberErrors.NotFound);
        return member.ToResponse();
    }
}
