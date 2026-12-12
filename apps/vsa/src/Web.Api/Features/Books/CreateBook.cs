using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Web.Api.Features.Books;

public sealed record CreateBookCommand(string Title, string Author, int Copies, decimal DailyLateFee) : IRequest<Guid>;

public sealed class CreateBookHandler(LibraryDbContext db) : IRequestHandler<CreateBookCommand, Guid>
{
    public async Task<Guid> Handle(CreateBookCommand request, CancellationToken cancellationToken)
    {
        BookValidations.Validate(request.Title, request.Author, request.Copies, request.DailyLateFee);

        var titleTaken = await db.Books
            .AnyAsync(b => b.Title.ToLower() == request.Title.ToLower(), cancellationToken);
        if (titleTaken)
        {
            throw new ConflictAppException(BookErrors.TitleNotUnique);
        }

        var book = new Book(Guid.NewGuid(), request.Title, request.Author, request.Copies, request.DailyLateFee);
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);
        return book.Id;
    }
}

internal static class BookValidations
{
    public static void Validate(string title, string author, int copies, decimal dailyLateFee)
    {
        var errors = new List<(string, string)>();
        if (string.IsNullOrWhiteSpace(title)) errors.Add(("title", "title is required."));
        else if (title.Length > 200) errors.Add(("title", "title must be at most 200 characters."));
        if (string.IsNullOrWhiteSpace(author)) errors.Add(("author", "author is required."));
        else if (author.Length > 100) errors.Add(("author", "author must be at most 100 characters."));
        if (copies is < 1 or > 100) errors.Add(("copies", "copies must be between 1 and 100."));
        if (dailyLateFee <= 0 || dailyLateFee > 10) errors.Add(("dailyLateFee", "dailyLateFee must be greater than 0 and at most 10."));
        if (errors.Count > 0) throw new ValidationAppException(errors);
    }
}

public static class CreateBookEndpoint
{
    public static IEndpointRouteBuilder MapCreateBook(this IEndpointRouteBuilder app)
    {
        app.MapPost("books", async (CreateBookRequest request, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(
                new CreateBookCommand(request.Title, request.Author, request.Copies, request.DailyLateFee), ct);
            return Results.Ok(id);
        });
        return app;
    }
}

public sealed record CreateBookRequest(string Title, string Author, int Copies, decimal DailyLateFee);
