using System.Net;
using System.Net.Http.Json;
using AcceptanceTests.Infrastructure;
using Shouldly;

namespace AcceptanceTests.Tasks;

[Trait("Category", "T02")]
public sealed class T02MemberTierTests(AppFactory factory) : ApiTest(factory)
{
    public const int StandardLoanDays = 14;
    public const int PremiumLoanDays = 21;

    [Fact]
    public async Task Members_default_to_standard_tier()
    {
        Guid memberId = await RegisterMemberAsync();

        (await ReadAsDictionaryAsync($"members/{memberId}"))["tier"].ShouldBe("Standard");
    }

    [Fact]
    public async Task Register_with_premium_tier_stores_it()
    {
        string email = $"{Guid.NewGuid():N}@example.com";

        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "members", new { email, name = "Premium Pat", tier = "Premium" });

        Guid memberId = await ReadIdAsync(response);
        (await ReadAsDictionaryAsync($"members/{memberId}"))["tier"].ShouldBe("Premium");
    }

    [Fact]
    public async Task Register_with_unknown_tier_fails_validation()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync(
            "members", new { email = $"{Guid.NewGuid():N}@example.com", name = "X", tier = "Gold" });

        await ShouldBeValidationErrorAsync(response);
    }

    [Fact]
    public async Task Change_tier_endpoint_updates_tier()
    {
        Guid memberId = await RegisterMemberAsync();

        HttpResponseMessage response = await Client.PutAsJsonAsync(
            $"members/{memberId}/tier", new { tier = "Premium" });

        await ShouldBeStatusAsync(response, HttpStatusCode.NoContent);
        (await ReadAsDictionaryAsync($"members/{memberId}"))["tier"].ShouldBe("Premium");
    }

    [Fact]
    public async Task Change_tier_unknown_member_returns_404()
    {
        HttpResponseMessage response = await Client.PutAsJsonAsync(
            $"members/{Guid.NewGuid()}/tier", new { tier = "Premium" });

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "Members.NotFound");
    }

    [Fact]
    public async Task Change_tier_unknown_value_fails_validation()
    {
        Guid memberId = await RegisterMemberAsync();

        HttpResponseMessage response = await Client.PutAsJsonAsync(
            $"members/{memberId}/tier", new { tier = "Gold" });

        await ShouldBeValidationErrorAsync(response);
    }

    [Fact]
    public async Task Premium_member_borrows_for_21_days()
    {
        Guid bookId = await AddBookAsync();
        HttpResponseMessage created = await Client.PostAsJsonAsync(
            "members", new { email = $"{Guid.NewGuid():N}@example.com", name = "Premium", tier = "Premium" });
        Guid memberId = await ReadIdAsync(created);
        Clock.SetUtcNow(At(1, 9));

        Guid loanId = await BorrowAsync(bookId, memberId);

        (await GetLoanAsync(loanId)).DueAt.ShouldBe(At(22, 9)); // + 21 days
    }

    [Fact]
    public async Task Standard_member_still_borrows_for_14_days()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));

        Guid loanId = await BorrowAsync(bookId, memberId);

        (await GetLoanAsync(loanId)).DueAt.ShouldBe(At(15, 9)); // + 14 days
    }

    [Fact]
    public async Task Tier_change_does_not_affect_existing_loans()
    {
        Guid bookId = await AddBookAsync();
        Guid memberId = await RegisterMemberAsync();
        Clock.SetUtcNow(At(1, 9));
        Guid loanId = await BorrowAsync(bookId, memberId); // standard: due At(15, 9)

        await Client.PutAsJsonAsync($"members/{memberId}/tier", new { tier = "Premium" });

        (await GetLoanAsync(loanId)).DueAt.ShouldBe(At(15, 9));
    }

    private async Task<Dictionary<string, object?>> ReadAsDictionaryAsync(string path)
    {
        HttpResponseMessage response = await Client.GetAsync(path);
        return await ReadOkAsync<Dictionary<string, object?>>(response);
    }
}
