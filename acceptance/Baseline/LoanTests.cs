using System.Net;
using System.Net.Http.Json;
using AcceptanceTests.Infrastructure;
using Shouldly;

namespace AcceptanceTests.Baseline;

[Trait("Category", "Baseline")]
public sealed class LoanTests(AppFactory factory) : ApiTest(factory)
{
    public const int StandardLoanDays = 14;
    public const int MaxActiveLoansPerMember = 5;

    [Fact]
    public async Task Borrow_creates_active_loan_due_in_14_days()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));

        Guid loanId = await BorrowAsync(bookId, memberId);

        LoanDto loan = await GetLoanAsync(loanId);
        loan.ShouldBe(new LoanDto(loanId, bookId, memberId, At(1, 9), At(15, 9), null, "Active", 0m));
    }

    [Fact]
    public async Task Borrow_unknown_book_returns_404()
    {
        Guid memberId = await RegisterMemberAsync();

        HttpResponseMessage response = await PostBorrowAsync(Guid.NewGuid(), memberId);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Books.NotFound");
    }

    [Fact]
    public async Task Borrow_unknown_member_returns_404()
    {
        Guid bookId = await AddBookAsync();

        HttpResponseMessage response = await PostBorrowAsync(bookId, Guid.NewGuid());

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Members.NotFound");
    }

    [Fact]
    public async Task Borrow_from_inactive_book_returns_400()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        await Client.PostAsync($"books/{bookId}/deactivate", null);

        HttpResponseMessage response = await PostBorrowAsync(bookId, memberId);

        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "Loans.BookInactive");
    }

    [Fact]
    public async Task Borrow_with_empty_ids_fails_validation()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync("loans", new { bookId = Guid.Empty, memberId = Guid.Empty });

        await ShouldBeValidationErrorAsync(response);
    }

    [Fact]
    public async Task Member_cannot_exceed_active_loan_limit()
    {
        Guid bookId = await AddBookAsync(copies: 10);
        Guid memberId = await RegisterMemberAsync();

        for (int i = 0; i < MaxActiveLoansPerMember; i++)
        {
            await BorrowAsync(bookId, memberId);
        }

        HttpResponseMessage response = await PostBorrowAsync(bookId, memberId);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "Loans.BorrowLimitExceeded");
    }

    [Fact]
    public async Task Returning_a_loan_frees_the_member_limit()
    {
        Guid bookId = await AddBookAsync(copies: 10);
        Guid memberId = await RegisterMemberAsync();
        for (int i = 0; i < MaxActiveLoansPerMember; i++)
        {
            await BorrowAsync(bookId, memberId);
        }
        Guid firstLoan = (await ReadOkAsync<List<LoanDto>>(await Client.GetAsync($"members/{memberId}/loans"))).First().Id;

        await ShouldBeStatusAsync(await ReturnLoanAsync(firstLoan), HttpStatusCode.NoContent);

        await ShouldBeStatusAsync(await PostBorrowAsync(bookId, memberId), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Return_is_idempotent_guarded()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Guid loanId = await BorrowAsync(bookId, memberId);
        await ReturnLoanAsync(loanId);

        HttpResponseMessage response = await ReturnLoanAsync(loanId);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "Loans.AlreadyReturned");
    }

    [Fact]
    public async Task Return_unknown_loan_returns_404()
    {
        HttpResponseMessage response = await Client.PostAsync($"loans/{Guid.NewGuid()}/return", null);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Loans.NotFound");
    }

    [Fact]
    public async Task Get_unknown_loan_returns_404()
    {
        HttpResponseMessage response = await Client.GetAsync($"loans/{Guid.NewGuid()}");

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Loans.NotFound");
    }

    [Fact]
    public async Task On_time_return_has_zero_fine()
    {
        Guid bookId = await AddBookAsync(dailyLateFee: 0.50m);
        Guid memberId = await RegisterMemberAsync();
        Guid loanId = await BorrowAsync(bookId, memberId);
        Clock.SetUtcNow(At(10, 0));

        await ShouldBeStatusAsync(await ReturnLoanAsync(loanId), HttpStatusCode.NoContent);

        LoanDto loan = await GetLoanAsync(loanId);
        loan.Status.ShouldBe("Returned");
        loan.ReturnedAt.ShouldBe(At(10, 0));
        loan.Fine.ShouldBe(0m);
    }

    [Fact]
    public async Task Late_return_ceils_partial_days_and_charges_captured_fee()
    {
        Guid bookId = await AddBookAsync(dailyLateFee: 0.50m);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 0));
        Guid loanId = await BorrowAsync(bookId, memberId); // borrowed At(1,0), due At(15,0)

        // Fee change after the loan must not affect it.
        await Client.PutAsJsonAsync($"books/{bookId}", new { title = Unique("Late"), author = "Author", copies = 3, dailyLateFee = 5.00m });

        Clock.SetUtcNow(At(18, 10)); // 3 days 10 hours late -> 4 charged days
        await ShouldBeStatusAsync(await ReturnLoanAsync(loanId), HttpStatusCode.NoContent);

        LoanDto loan = await GetLoanAsync(loanId);
        loan.Fine.ShouldBe(2.00m); // 4 * 0.50, the captured fee
        loan.ReturnedAt.ShouldBe(At(18, 10));
    }

    [Fact]
    public async Task Exact_due_moment_return_has_zero_fine()
    {
        Guid bookId = await AddBookAsync(dailyLateFee: 0.50m);
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid loanId = await BorrowAsync(bookId, memberId); // due At(15, 9)

        Clock.SetUtcNow(At(15, 9));
        await ShouldBeStatusAsync(await ReturnLoanAsync(loanId), HttpStatusCode.NoContent);

        (await GetLoanAsync(loanId)).Fine.ShouldBe(0m);
    }

    [Fact]
    public async Task Member_loans_are_ordered_by_borrow_time_and_include_returned()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid first = await BorrowAsync(bookId, memberId);
        Clock.SetUtcNow(At(2, 9));
        Guid second = await BorrowAsync(bookId, memberId);
        Clock.SetUtcNow(At(3, 9));
        Guid third = await BorrowAsync(bookId, memberId);
        await ReturnLoanAsync(second);

        List<LoanDto> loans = await ReadOkAsync<List<LoanDto>>(await Client.GetAsync($"members/{memberId}/loans"));

        loans.Select(l => l.Id).ShouldBe(new[] { first, second, third });
        loans.Single(l => l.Id == second).Status.ShouldBe("Returned");
    }

    [Fact]
    public async Task Member_loans_unknown_member_returns_404()
    {
        HttpResponseMessage response = await Client.GetAsync($"members/{Guid.NewGuid()}/loans");

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Members.NotFound");
    }

    [Fact]
    public async Task Deactivate_book_with_active_loan_conflicts_until_returned()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Guid loanId = await BorrowAsync(bookId, memberId);

        HttpResponseMessage during = await Client.PostAsync($"books/{bookId}/deactivate", null);
        during.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        await ReturnLoanAsync(loanId);
        HttpResponseMessage after = await Client.PostAsync($"books/{bookId}/deactivate", null);
        after.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
