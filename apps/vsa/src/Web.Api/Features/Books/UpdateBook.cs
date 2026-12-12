using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Books;

public sealed record UpdateBookCommand(Guid BookId, string Title, string Author, int Copies, decimal DailyLateFee) : IRequest;

public sealed class UpdateBookHandler(LibraryDbContext db) : IRequestHandler<UpdateBookCommand>
{
    public async Task Handle(UpdateBookCommand request, CancellationToken cancellationToken)
    {
        BookValidations.Validate(request.Title, request.Author, request.Copies, request.DailyLateFee);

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

public static class UpdateBookEndpoint
{
    public static IEndpointRouteBuilder MapUpdateBook(this IEndpointRouteBuilder app)
    {
        app.MapPut("books/{id:guid}", async (Guid id, UpdateBookRequest request, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new UpdateBookCommand(id, request.Title, request.Author, request.Copies, request.DailyLateFee), ct);
            return Results.NoContent();
        });
        return app;
    }
}

public sealed record UpdateBookRequest(string Title, string Author, int Copies, decimal DailyLateFee);
