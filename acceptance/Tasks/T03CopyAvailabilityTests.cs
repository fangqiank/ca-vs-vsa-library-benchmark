using System.Net;
using System.Net.Http.Json;
using AcceptanceTests.Infrastructure;
using Shouldly;

namespace AcceptanceTests.Tasks;

[Trait("Category", "T03")]
public sealed class T03CopyAvailabilityTests(AppFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Cannot_borrow_when_every_copy_is_on_loan()
    {
        Guid bookId = await AddBookAsync(copies: 2);
        Guid alice = await RegisterMemberAsync();
        Guid bob = await RegisterMemberAsync();
        Guid carol = await RegisterMemberAsync();
        await BorrowAsync(bookId, alice);
        await BorrowAsync(bookId, bob);

        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "loans", new { bookId, memberId = carol });

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "Loans.NoCopiesAvailable");
    }

    [Fact]
    public async Task Can_borrow_up_to_the_copy_count()
    {
        Guid bookId = await AddBookAsync(copies: 2);
        Guid alice = await RegisterMemberAsync();
        Guid bob = await RegisterMemberAsync();

        await ShouldBeStatusAsync(await PostBorrowAsync(bookId, alice), HttpStatusCode.OK);
        await ShouldBeStatusAsync(await PostBorrowAsync(bookId, bob), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Single_copy_cannot_go_to_two_members()
    {
        Guid bookId = await AddBookAsync(copies: 1);
        Guid alice = await RegisterMemberAsync();
        Guid bob = await RegisterMemberAsync();
        await BorrowAsync(bookId, alice);

        HttpResponseMessage response = await PostBorrowAsync(bookId, bob);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "Loans.NoCopiesAvailable");
    }

    [Fact]
    public async Task Returned_loan_frees_its_copy()
    {
        Guid bookId = await AddBookAsync(copies: 1);
        Guid alice = await RegisterMemberAsync();
        Guid bob = await RegisterMemberAsync();
        Guid loanId = await BorrowAsync(bookId, alice);
        await ReturnLoanAsync(loanId);

        HttpResponseMessage response = await PostBorrowAsync(bookId, bob);

        await ShouldBeStatusAsync(response, HttpStatusCode.OK);
    }

    [Fact]
    public async Task Inactive_book_reports_inactive_not_no_copies()
    {
        Guid bookId = await AddBookAsync(copies: 1);
        Guid memberId = await RegisterMemberAsync();
        await Client.PostAsync($"books/{bookId}/deactivate", null);

        HttpResponseMessage response = await PostBorrowAsync(bookId, memberId);

        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "Loans.BookInactive");
    }
}
