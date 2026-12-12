using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Shouldly;

namespace AcceptanceTests.Infrastructure;

[Collection(nameof(AppCollection))]
public abstract class ApiTest
{
    /// <summary>"Now" at the start of every test. Loans are made on the days after it.</summary>
    public static readonly DateTimeOffset Epoch = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected ApiTest(AppFactory factory)
    {
        Client = factory.CreateClient();
        Clock = factory.Clock;
        Clock.SetUtcNow(Epoch);
    }

    protected HttpClient Client { get; }

    protected TestClock Clock { get; }

    /// <summary>UTC timestamp on day <paramref name="day"/> after the epoch, e.g. At(1, 9) = 2030-01-02T09:00Z.</summary>
    protected static DateTime At(int day, int hour, int minute = 0) =>
        Epoch.UtcDateTime.Date.AddDays(day).AddHours(hour).AddMinutes(minute);

    protected static DateOnly Day(int day) => DateOnly.FromDateTime(Epoch.UtcDateTime.AddDays(day));

    protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    // ---------- Books ----------

    protected async Task<Guid> AddBookAsync(int copies = 3, decimal dailyLateFee = 0.50m, string? title = null, string author = "Author")
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "books",
            new { title = title ?? Unique("Book"), author, copies, dailyLateFee });

        return await ReadIdAsync(response);
    }

    protected async Task<BookDto> GetBookAsync(Guid bookId) =>
        await ReadOkAsync<BookDto>(await Client.GetAsync($"books/{bookId}"));

    // ---------- Members ----------

    protected async Task<Guid> RegisterMemberAsync(string? email = null, string name = "Test Member")
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "members",
            new { email = email ?? $"{Guid.NewGuid():N}@example.com", name });

        return await ReadIdAsync(response);
    }

    // ---------- Loans ----------

    protected async Task<Guid> BorrowAsync(Guid bookId, Guid memberId)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync("loans", new { bookId, memberId });
        return await ReadIdAsync(response);
    }

    protected async Task<HttpResponseMessage> PostBorrowAsync(Guid bookId, Guid memberId) =>
        await Client.PostAsJsonAsync("loans", new { bookId, memberId });

    protected async Task<LoanDto> GetLoanAsync(Guid loanId) =>
        await ReadOkAsync<LoanDto>(await Client.GetAsync($"loans/{loanId}"));

    protected async Task<HttpResponseMessage> ReturnLoanAsync(Guid loanId) =>
        await Client.PostAsync($"loans/{loanId}/return", null);

    // ---------- Assertions ----------

    protected static async Task<Guid> ReadIdAsync(HttpResponseMessage response)
    {
        await ShouldBeStatusAsync(response, HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<Guid>(Json);
    }

    protected static async Task<T> ReadOkAsync<T>(HttpResponseMessage response)
    {
        await ShouldBeStatusAsync(response, HttpStatusCode.OK);
        T? value = await response.Content.ReadFromJsonAsync<T>(Json);
        return value ?? throw new ShouldAssertException("Response body was empty.");
    }

    protected static async Task ShouldBeStatusAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
        {
            string body = await response.Content.ReadAsStringAsync();
            throw new ShouldAssertException(
                $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.PathAndQuery} " +
                $"returned {(int)response.StatusCode}, expected {(int)expected}. Body: {body}");
        }
    }

    /// <summary>Asserts a ProblemDetails response with the given status and error code (title).</summary>
    protected static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        await ShouldBeStatusAsync(response, status);
        ProblemDto? problem = await response.Content.ReadFromJsonAsync<ProblemDto>(Json);
        problem.ShouldNotBeNull();
        problem.Title.ShouldBe(code);
    }

    protected static Task ShouldBeValidationErrorAsync(HttpResponseMessage response) =>
        ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "Validation.General");
}
