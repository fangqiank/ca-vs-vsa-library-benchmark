using System.Net;
using System.Net.Http.Json;
using AcceptanceTests.Infrastructure;
using Shouldly;

namespace AcceptanceTests.Tasks;

[Trait("Category", "T04")]
public sealed class T04CirculationTests(AppFactory factory) : ApiTest(factory)
{
    private async Task<CirculationDto> CirculationAsync(Guid bookId, DateOnly from, DateOnly to) =>
        await ReadOkAsync<CirculationDto>(await Client.GetAsync($"books/{bookId}/circulation?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"));

    [Fact]
    public async Task Report_counts_loans_in_range()
    {
        Guid bookId = await AddBookAsync(copies: 10);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(2, 9));
        Guid inRange = await BorrowAsync(bookId, memberId);
        Clock.SetUtcNow(At(20, 9));
        Guid outOfRange = await BorrowAsync(bookId, memberId);

        CirculationDto report = await CirculationAsync(bookId, Day(1), Day(10));

        report.BookId.ShouldBe(bookId);
        report.LoanCount.ShouldBe(1);
        report.ActiveLoans.ShouldBe(1);
        report.TotalFines.ShouldBe(0m);
    }

    [Fact]
    public async Task Report_boundaries_are_inclusive()
    {
        Guid bookId = await AddBookAsync(copies: 10);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 0));
        await BorrowAsync(bookId, memberId);
        Clock.SetUtcNow(At(10, 23, 59));
        await BorrowAsync(bookId, memberId);

        CirculationDto report = await CirculationAsync(bookId, Day(1), Day(10));

        report.LoanCount.ShouldBe(2);
    }

    [Fact]
    public async Task Report_counts_active_loans_only_as_active()
    {
        Guid bookId = await AddBookAsync(copies: 10);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid returned = await BorrowAsync(bookId, memberId);
        Clock.SetUtcNow(At(2, 9));
        await BorrowAsync(bookId, memberId);
        Clock.SetUtcNow(At(5, 9));
        await ReturnLoanAsync(returned);

        CirculationDto report = await CirculationAsync(bookId, Day(1), Day(10));

        report.LoanCount.ShouldBe(2);
        report.ActiveLoans.ShouldBe(1);
    }

    [Fact]
    public async Task Report_sums_fines_of_loans_in_range()
    {
        Guid bookId = await AddBookAsync(copies: 10, dailyLateFee: 0.50m);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid late = await BorrowAsync(bookId, memberId); // due At(15, 9)
        Clock.SetUtcNow(At(2, 9));
        await BorrowAsync(bookId, memberId);
        Clock.SetUtcNow(At(18, 9)); // 3 days late
        await ReturnLoanAsync(late);

        CirculationDto report = await CirculationAsync(bookId, Day(1), Day(10));

        report.TotalFines.ShouldBe(1.50m);
    }

    [Fact]
    public async Task Report_from_after_to_fails_validation()
    {
        Guid bookId = await AddBookAsync();

        HttpResponseMessage response = await Client.GetAsync(
            $"books/{bookId}/circulation?from={Day(5):yyyy-MM-dd}&to={Day(1):yyyy-MM-dd}");

        await ShouldBeValidationErrorAsync(response);
    }

    [Fact]
    public async Task Report_range_longer_than_92_days_fails_validation()
    {
        Guid bookId = await AddBookAsync();

        HttpResponseMessage response = await Client.GetAsync(
            $"books/{bookId}/circulation?from={Day(1):yyyy-MM-dd}&to={Day(94):yyyy-MM-dd}");

        await ShouldBeValidationErrorAsync(response);
    }

    [Fact]
    public async Task Report_range_of_92_days_is_allowed()
    {
        Guid bookId = await AddBookAsync();

        HttpResponseMessage response = await Client.GetAsync(
            $"books/{bookId}/circulation?from={Day(1):yyyy-MM-dd}&to={Day(92):yyyy-MM-dd}");

        await ShouldBeStatusAsync(response, HttpStatusCode.OK);
    }

    [Fact]
    public async Task Report_unknown_book_returns_404()
    {
        HttpResponseMessage response = await Client.GetAsync(
            $"books/{Guid.NewGuid()}/circulation?from={Day(1):yyyy-MM-dd}&to={Day(2):yyyy-MM-dd}");

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Books.NotFound");
    }
}
