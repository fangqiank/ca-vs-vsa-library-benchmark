using System.Net;
using System.Net.Http.Json;
using AcceptanceTests.Infrastructure;
using Shouldly;

namespace AcceptanceTests.Tasks;

[Trait("Category", "T01")]
public sealed class T01RenewTests(AppFactory factory) : ApiTest(factory)
{
    public const int RenewDays = 14;

    [Fact]
    public async Task Renew_extends_dueAt_from_current_dueAt_not_from_now()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid loanId = await BorrowAsync(bookId, memberId); // due At(15, 9)

        Clock.SetUtcNow(At(10, 9)); // renew 9 days later
        HttpResponseMessage response = await Client.PostAsync($"loans/{loanId}/renew", null);

        await ShouldBeStatusAsync(response, HttpStatusCode.NoContent);
        (await GetLoanAsync(loanId)).DueAt.ShouldBe(At(29, 9)); // due + 14, not now + 14
    }

    [Fact]
    public async Task Renew_can_be_repeated()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid loanId = await BorrowAsync(bookId, memberId); // due At(15, 9)

        await ShouldBeStatusAsync(await Client.PostAsync($"loans/{loanId}/renew", null), HttpStatusCode.NoContent);
        await ShouldBeStatusAsync(await Client.PostAsync($"loans/{loanId}/renew", null), HttpStatusCode.NoContent);

        (await GetLoanAsync(loanId)).DueAt.ShouldBe(At(43, 9));
    }

    [Fact]
    public async Task Renew_does_not_touch_returned_at_or_fine()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Guid loanId = await BorrowAsync(bookId, memberId);

        await ShouldBeStatusAsync(await Client.PostAsync($"loans/{loanId}/renew", null), HttpStatusCode.NoContent);

        LoanDto loan = await GetLoanAsync(loanId);
        loan.ReturnedAt.ShouldBeNull();
        loan.Fine.ShouldBe(0m);
        loan.Status.ShouldBe("Active");
    }

    [Fact]
    public async Task Renew_unknown_loan_returns_404()
    {
        HttpResponseMessage response = await Client.PostAsync($"loans/{Guid.NewGuid()}/renew", null);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Loans.NotFound");
    }

    [Fact]
    public async Task Renew_returned_loan_returns_conflict()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Guid loanId = await BorrowAsync(bookId, memberId);
        await ReturnLoanAsync(loanId);

        HttpResponseMessage response = await Client.PostAsync($"loans/{loanId}/renew", null);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "Loans.AlreadyReturned");
    }
}
