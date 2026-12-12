using System.Net;
using System.Net.Http.Json;
using AcceptanceTests.Infrastructure;
using Shouldly;

namespace AcceptanceTests.Baseline;

[Trait("Category", "Baseline")]
public sealed class BookTests(AppFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Added_book_is_active_and_readable()
    {
        Guid bookId = await AddBookAsync(copies: 2, dailyLateFee: 1.25m, title: Unique("Title"), author: "Ada-author");

        BookDto book = await GetBookAsync(bookId);
        book.ShouldBe(new BookDto(bookId, book.Title, "Ada-author", 2, 1.25m, true));
    }

    [Fact]
    public async Task Added_book_trims_nothing_but_stores_exact_title()
    {
        string title = Unique("Exact");
        Guid bookId = await AddBookAsync(title: title);

        BookDto book = await GetBookAsync(bookId);
        book.Title.ShouldBe(title);
    }

    [Fact]
    public async Task List_returns_active_books_ordered_by_title()
    {
        string bTitle = Unique("B-");
        string aTitle = Unique("A-");
        Guid bId = await AddBookAsync(title: bTitle);
        Guid aId = await AddBookAsync(title: aTitle);

        List<BookDto> books = await ReadOkAsync<List<BookDto>>(await Client.GetAsync("books"));

        books.Select(b => b.Id).ShouldContain(aId);
        books.Select(b => b.Id).ShouldContain(bId);
        List<string> titles = books.Select(b => b.Title).ToList();
        titles.ShouldBe(titles.OrderBy(t => t).ToList());
    }

    [Fact]
    public async Task List_filters_by_minCopies()
    {
        Guid small = await AddBookAsync(copies: 1);
        Guid large = await AddBookAsync(copies: 9);

        List<BookDto> books = await ReadOkAsync<List<BookDto>>(await Client.GetAsync("books?minCopies=5"));

        books.ShouldContain(b => b.Id == large);
        books.ShouldNotContain(b => b.Id == small);
    }

    [Fact]
    public async Task Update_changes_fields()
    {
        Guid bookId = await AddBookAsync(copies: 2, dailyLateFee: 0.50m);

        HttpResponseMessage response = await Client.PutAsJsonAsync(
            $"books/{bookId}", new { title = Unique("Updated"), author = "New", copies = 7, dailyLateFee = 1.00m });

        await ShouldBeStatusAsync(response, HttpStatusCode.NoContent);
        BookDto book = await GetBookAsync(bookId);
        book.Copies.ShouldBe(7);
        book.DailyLateFee.ShouldBe(1.00m);
        book.Author.ShouldBe("New");
    }

    [Fact]
    public async Task Deactivate_deactivates()
    {
        Guid bookId = await AddBookAsync();

        HttpResponseMessage response = await Client.PostAsync($"books/{bookId}/deactivate", null);

        await ShouldBeStatusAsync(response, HttpStatusCode.NoContent);
        (await GetBookAsync(bookId)).IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task Deactivated_book_disappears_from_list()
    {
        Guid bookId = await AddBookAsync();
        await Client.PostAsync($"books/{bookId}/deactivate", null);

        List<BookDto> books = await ReadOkAsync<List<BookDto>>(await Client.GetAsync("books"));

        books.ShouldNotContain(b => b.Id == bookId);
    }

    [Fact]
    public async Task Get_unknown_book_returns_404()
    {
        HttpResponseMessage response = await Client.GetAsync($"books/{Guid.NewGuid()}");

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Books.NotFound");
    }

    [Fact]
    public async Task Update_unknown_book_returns_404()
    {
        HttpResponseMessage response = await Client.PutAsJsonAsync(
            $"books/{Guid.NewGuid()}", new { title = Unique("T"), author = "A", copies = 1, dailyLateFee = 0.50m });

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Books.NotFound");
    }

    [Fact]
    public async Task Deactivate_unknown_book_returns_404()
    {
        HttpResponseMessage response = await Client.PostAsync($"books/{Guid.NewGuid()}/deactivate", null);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Books.NotFound");
    }

    [Fact]
    public async Task Title_must_be_unique_ignoring_case()
    {
        string title = Unique("Dupe");
        await AddBookAsync(title: title);

        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "books", new { title = title.ToUpperInvariant(), author = "Other", copies = 1, dailyLateFee = 0.50m });

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "Books.TitleNotUnique");
    }

    [Fact]
    public async Task Renaming_book_to_its_own_title_is_allowed()
    {
        string title = Unique("Same");
        Guid bookId = await AddBookAsync(title: title);

        HttpResponseMessage response = await Client.PutAsJsonAsync(
            $"books/{bookId}", new { title, author = "Author", copies = 2, dailyLateFee = 0.50m });

        await ShouldBeStatusAsync(response, HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Deactivate_twice_returns_conflict()
    {
        Guid bookId = await AddBookAsync();
        await Client.PostAsync($"books/{bookId}/deactivate", null);

        HttpResponseMessage response = await Client.PostAsync($"books/{bookId}/deactivate", null);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "Books.AlreadyInactive");
    }

    [Theory]
    [InlineData("")]
    [InlineData("TOO_LONG")]
    public async Task Rejects_invalid_title(string title)
    {
        title = title == "TOO_LONG" ? new string('t', 201) : title;

        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "books", new { title, author = "A", copies = 1, dailyLateFee = 0.50m });

        await ShouldBeValidationErrorAsync(response);
    }

    [Theory]
    [InlineData("")]
    [InlineData("TOO_LONG")]
    public async Task Rejects_invalid_author(string author)
    {
        author = author == "TOO_LONG" ? new string('a', 101) : author;

        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "books", new { title = Unique("T"), author, copies = 1, dailyLateFee = 0.50m });

        await ShouldBeValidationErrorAsync(response);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-1)]
    public async Task Rejects_invalid_copies(int copies)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "books", new { title = Unique("T"), author = "A", copies, dailyLateFee = 0.50m });

        await ShouldBeValidationErrorAsync(response);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.5)]
    [InlineData(10.01)]
    public async Task Rejects_invalid_dailyLateFee(decimal dailyLateFee)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "books", new { title = Unique("T"), author = "A", copies = 1, dailyLateFee });

        await ShouldBeValidationErrorAsync(response);
    }

    [Theory]
    [InlineData("", 1, 0.50)]
    [InlineData("T", 0, 0.50)]
    [InlineData("T", 1, 0)]
    public async Task Update_rejects_invalid_fields(string title, int copies, decimal dailyLateFee)
    {
        Guid bookId = await AddBookAsync();

        HttpResponseMessage response = await Client.PutAsJsonAsync(
            $"books/{bookId}", new { title, author = "A", copies, dailyLateFee });

        await ShouldBeValidationErrorAsync(response);
    }
}
