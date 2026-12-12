namespace CleanArch.Domain;

/// <summary>Slot rules, overlap detection and pricing for bookings.</summary>
public static class BookingPolicy
{
    public static readonly TimeSpan MinDuration = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);
    public static readonly TimeSpan OpeningAt = TimeSpan.FromHours(8);
    public static readonly TimeSpan ClosingAt = TimeSpan.FromHours(20);

    /// <summary>Field-level slot rules for creating a booking. All failures are Validation.General.</summary>
    public static List<(string Field, string Message)> ValidateSlot(DateTime startUtc, DateTime endUtc)
    {
        var errors = new List<(string Field, string Message)>();

        if (startUtc >= endUtc)
        {
            errors.Add(("start", "start must be before end."));
        }

        if (!IsOnBoundary(startUtc) || !IsOnBoundary(endUtc))
        {
            errors.Add(("start", "start and end must fall on 30-minute boundaries."));
        }

        var duration = endUtc - startUtc;
        if (duration < MinDuration || duration > MaxDuration)
        {
            errors.Add(("start", "duration must be between 30 minutes and 8 hours."));
        }

        if (startUtc.Date != endUtc.Date)
        {
            errors.Add(("start", "booking must start and end on the same UTC day."));
        }

        var opens = startUtc.Date + OpeningAt;
        var closes = startUtc.Date + ClosingAt;
        if (startUtc < opens || endUtc > closes)
        {
            errors.Add(("start", "booking must be inside opening hours (08:00-20:00 UTC)."));
        }

        return errors;
    }

    private static bool IsOnBoundary(DateTime value) =>
        value.Minute is 0 or 30 && value.Second == 0 && value.Millisecond == 0;

    /// <summary>True when the candidate interval conflicts with a confirmed booking.</summary>
    public static bool ConflictsWith(IEnumerable<Booking> confirmedBookings, DateTime startUtc, DateTime endUtc)
    {
        return confirmedBookings.Any(b => startUtc <= b.End && b.Start <= endUtc);
    }

    /// <summary>totalPrice = hourlyRate * durationInHours, 2 decimals, midpoint away from zero.</summary>
    public static decimal Price(decimal hourlyRate, DateTime startUtc, DateTime endUtc)
    {
        var hours = (decimal)(endUtc - startUtc).TotalHours;
        return Math.Round(hourlyRate * hours, 2, MidpointRounding.AwayFromZero);
    }
}
