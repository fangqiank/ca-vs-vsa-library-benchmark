using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Books;

public sealed record DeactivateBookCommand(Guid BookId) : IRequest;

public sealed class DeactivateBookHandler(LibraryDbContext db) : IRequestHandler<DeactivateBookCommand>
{
    public async Task Handle(DeactivateBookCommand request, CancellationToken cancellationToken)
    {
        var book = await db.Books.FindAsync([request.BookId], cancellationToken)
                   ?? throw new NotFoundAppException(BookErrors.NotFound);

        if (!book.IsActive)
        {
            throw new ConflictAppException(BookErrors.AlreadyInactive);
        }

        var hasActiveLoans = await db.Loans
            .AnyAsync(l => l.BookId == book.Id && l.Status == LoanStatus.Active, cancellationToken);
        if (hasActiveLoans)
        {
            throw new ConflictAppException(BookErrors.HasActiveLoans);
        }

        book.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
    }
}

public static class DeactivateBookEndpoint
{
    public static IEndpointRouteBuilder MapDeactivateBook(this IEndpointRouteBuilder app)
    {
        app.MapPost("books/{id:guid}/deactivate", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new DeactivateBookCommand(id), ct);
            return Results.NoContent();
        });
        return app;
    }
}
