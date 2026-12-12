namespace CleanArch.Domain;

/// <summary>Lending limits, copy availability and fine calculation.</summary>
public static class LendingPolicy
{
    public const int StandardLoanPeriodDays = 14;
    public const int MaxActiveLoansPerMember = 5;

    /// <summary>True when the book has more active loans than copies on the shelf.</summary>
    public static bool ExceedsCopies(int activeLoans, int copies)
    {
        return activeLoans > copies;
    }

    /// <summary>fine = dailyLateFee * daysLate, days rounded up, money rounded to 2 decimals.</summary>
    public static decimal Fine(decimal dailyLateFee, DateTime dueAt, DateTime returnedAtUtc)
    {
        var daysLate = (returnedAtUtc - dueAt).TotalDays;
        if (daysLate <= 0)
        {
            return 0m;
        }

        var wholeDays = (decimal)Math.Ceiling(daysLate);
        return Math.Round(wholeDays * dailyLateFee, 2, MidpointRounding.AwayFromZero);
    }
}
