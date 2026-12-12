using CleanArch.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Books;

public sealed record UpdateBookCommand(Guid BookId, string Title, string Author, int Copies, decimal DailyLateFee) : IRequest;

public sealed class UpdateBookHandler(IApplicationDbContext db) : IRequestHandler<UpdateBookCommand>
{
    public async Task Handle(UpdateBookCommand request, CancellationToken cancellationToken)
    {
        CreateBookHandler.Validate(request.Title, request.Author, request.Copies, request.DailyLateFee);

        var book = await db.Books.FindAsync([request.BookId], cancellationToken)
                   ?? throw new NotFoundAppException(BookErrors.NotFound);

        var titleTaken = await db.Books
            .AnyAsync(b => b.Id != book.Id && b.Title.ToLower() == request.Title.ToLower(), cancellationToken);
        if (titleTaken)
        {
            throw new ConflictAppException(BookErrors.TitleNotUnique);
        }

        book.Update(request.Title, request.Author, request.Copies, request.DailyLateFee);
        await db.SaveChangesAsync(cancellationToken);
    }
}
