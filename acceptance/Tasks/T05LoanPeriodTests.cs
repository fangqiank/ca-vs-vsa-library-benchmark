using System.Net;
using System.Net.Http.Json;
using AcceptanceTests.Infrastructure;
using Shouldly;

namespace AcceptanceTests.Tasks;

[Trait("Category", "T05")]
public sealed class T05LoanPeriodTests(AppFactory factory) : ApiTest(factory)
{
    // Deserialization target for the book response: only the fields we assert on.
    // A Dictionary<string, int> fails on the Guid id; a JsonElement comparison is
    // never equal to a C# primitive. Typed record avoids both false negatives.
    private sealed record BookPeriodView(Guid Id, int LoanPeriodDays);

    [Fact]
    public async Task New_books_default_to_14_day_period()
    {
        Guid bookId = await AddBookAsync();

        (await ReadOkAsync<BookPeriodView>(await Client.GetAsync($"books/{bookId}"))).LoanPeriodDays
            .ShouldBe(14);
    }

    [Fact]
    public async Task Create_with_custom_period_stores_it()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "books", new { title = Unique("Period"), author = "A", copies = 1, dailyLateFee = 0.50m, loanPeriodDays = 7 });

        Guid bookId = await ReadIdAsync(response);
        (await ReadOkAsync<BookPeriodView>(await Client.GetAsync($"books/{bookId}"))).LoanPeriodDays
            .ShouldBe(7);
    }

    [Fact]
    public async Task Update_without_period_keeps_current()
    {
        HttpResponseMessage created = await Client.PostAsJsonAsync(
            "books", new { title = Unique("Keep"), author = "A", copies = 1, dailyLateFee = 0.50m, loanPeriodDays = 30 });
        Guid bookId = await ReadIdAsync(created);

        await ShouldBeStatusAsync(await Client.PutAsJsonAsync(
            $"books/{bookId}", new { title = Unique("Keep2"), author = "B", copies = 2, dailyLateFee = 0.50m }), HttpStatusCode.NoContent);

        (await ReadOkAsync<BookPeriodView>(await Client.GetAsync($"books/{bookId}"))).LoanPeriodDays
            .ShouldBe(30);
    }

    [Fact]
    public async Task Update_can_change_period()
    {
        Guid bookId = await AddBookAsync();

        await ShouldBeStatusAsync(await Client.PutAsJsonAsync(
            $"books/{bookId}", new { title = Unique("P"), author = "A", copies = 1, dailyLateFee = 0.50m, loanPeriodDays = 7 }), HttpStatusCode.NoContent);

        (await ReadOkAsync<BookPeriodView>(await Client.GetAsync($"books/{bookId}"))).LoanPeriodDays
            .ShouldBe(7);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(91)]
    [InlineData(-5)]
    public async Task Create_rejects_invalid_period(int loanPeriodDays)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "books", new { title = Unique("Bad"), author = "A", copies = 1, dailyLateFee = 0.50m, loanPeriodDays });

        await ShouldBeValidationErrorAsync(response);
    }

    [Fact]
    public async Task Borrow_uses_the_books_period()
    {
        HttpResponseMessage created = await Client.PostAsJsonAsync(
            "books", new { title = Unique("Fast"), author = "A", copies = 1, dailyLateFee = 0.50m, loanPeriodDays = 7 });
        Guid bookId = await ReadIdAsync(created);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));

        Guid loanId = await BorrowAsync(bookId, memberId);

        (await GetLoanAsync(loanId)).DueAt.ShouldBe(At(8, 9)); // + 7 days
    }

    [Fact]
    public async Task Period_captured_at_borrow_time()
    {
        HttpResponseMessage created = await Client.PostAsJsonAsync(
            "books", new { title = Unique("Snap"), author = "A", copies = 1, dailyLateFee = 0.50m, loanPeriodDays = 7 });
        Guid bookId = await ReadIdAsync(created);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid loanId = await BorrowAsync(bookId, memberId); // due At(8, 9)

        await Client.PutAsJsonAsync(
            $"books/{bookId}", new { title = Unique("Snap2"), author = "A", copies = 1, dailyLateFee = 0.50m, loanPeriodDays = 30 });

        (await GetLoanAsync(loanId)).DueAt.ShouldBe(At(8, 9));
    }

    [Fact]
    public async Task Renew_extends_by_the_books_period()
    {
        HttpResponseMessage created = await Client.PostAsJsonAsync(
            "books", new { title = Unique("Ren"), author = "A", copies = 1, dailyLateFee = 0.50m, loanPeriodDays = 7 });
        Guid bookId = await ReadIdAsync(created);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid loanId = await BorrowAsync(bookId, memberId); // due At(8, 9)

        await ShouldBeStatusAsync(await Client.PostAsync($"loans/{loanId}/renew", null), HttpStatusCode.NoContent);

        (await GetLoanAsync(loanId)).DueAt.ShouldBe(At(15, 9)); // + 7 days
    }
}
