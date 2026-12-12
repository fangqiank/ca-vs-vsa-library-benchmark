using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Members;

public sealed record RegisterMemberCommand(string Email, string Name) : IRequest<Guid>;

public sealed class RegisterMemberHandler(IApplicationDbContext db) : IRequestHandler<RegisterMemberCommand, Guid>
{
    public async Task<Guid> Handle(RegisterMemberCommand request, CancellationToken cancellationToken)
    {
        Validate(request.Email, request.Name);

        var email = request.Email.Trim().ToLowerInvariant();
        var emailTaken = await db.Members
            .AnyAsync(m => m.Email == email, cancellationToken);
        if (emailTaken)
        {
            throw new ConflictAppException(MemberErrors.EmailNotUnique);
        }

        var member = new Member(Guid.NewGuid(), email, request.Name);
        db.Members.Add(member);
        await db.SaveChangesAsync(cancellationToken);
        return member.Id;
    }

    internal static void Validate(string email, string name)
    {
        var errors = new List<(string, string)>();
        var trimmed = email.Trim();
        if (trimmed.Length == 0 || trimmed.Length > 200 || !trimmed.Contains('@'))
        {
            errors.Add(("email", "email must be a valid address of at most 200 characters."));
        }
        if (string.IsNullOrWhiteSpace(name)) errors.Add(("name", "name is required."));
        else if (name.Length > 100) errors.Add(("name", "name must be at most 100 characters."));
        if (errors.Count > 0) throw new ValidationAppException(errors);
    }
}
