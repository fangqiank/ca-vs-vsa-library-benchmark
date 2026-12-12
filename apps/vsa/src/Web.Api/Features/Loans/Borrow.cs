using MediatR;
using Microsoft.EntityFrameworkCore;
using Web.Api.Features.Books;
using Web.Api.Features.Members;

namespace Web.Api.Features.Loans;

public sealed record BorrowCommand(Guid BookId, Guid MemberId) : IRequest<Guid>;

public sealed class BorrowHandler(LibraryDbContext db, TimeProvider timeProvider)
    : IRequestHandler<BorrowCommand, Guid>
{
    public async Task<Guid> Handle(BorrowCommand request, CancellationToken cancellationToken)
    {
        var errors = new List<(string Field, string Message)>();
        if (request.BookId == Guid.Empty) errors.Add(("bookId", "bookId is required."));
        if (request.MemberId == Guid.Empty) errors.Add(("memberId", "memberId is required."));
        if (errors.Count > 0)
        {
            throw new ValidationAppException(errors);
        }

        var book = await db.Books.FindAsync([request.BookId], cancellationToken)
                   ?? throw new NotFoundAppException(BookErrors.NotFound);
        _ = await db.Members.FindAsync([request.MemberId], cancellationToken)
            ?? throw new NotFoundAppException(MemberErrors.NotFound);

        if (!book.IsActive)
        {
            throw new BusinessRuleAppException(LoanErrors.BookInactive);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var activeForBook = await db.Loans
            .CountAsync(l => l.BookId == book.Id && l.Status == LoanStatus.Active, cancellationToken);
        if (LendingPolicy.ExceedsCopies(activeForBook, book.Copies))
        {
            throw new ConflictAppException(LoanErrors.NoCopiesAvailable);
        }

        var activeForMember = await db.Loans
            .CountAsync(l => l.MemberId == request.MemberId && l.Status == LoanStatus.Active, cancellationToken);
        if (activeForMember >= LendingPolicy.MaxActiveLoansPerMember)
        {
            throw new ConflictAppException(LoanErrors.BorrowLimitExceeded);
        }

        var loan = new Loan(
            Guid.NewGuid(), book.Id, request.MemberId, now,
            now.AddDays(LendingPolicy.StandardLoanPeriodDays), book.DailyLateFee);
        db.Loans.Add(loan);
        await db.SaveChangesAsync(cancellationToken);
        return loan.Id;
    }
}

public static class BorrowEndpoint
{
    public static IEndpointRouteBuilder MapBorrow(this IEndpointRouteBuilder app)
    {
        app.MapPost("loans", async (BorrowRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(new BorrowCommand(request.BookId, request.MemberId), ct);
            return Results.Ok(id);
        });
        return app;
    }
}

public sealed record BorrowRequest(Guid BookId, Guid MemberId);
