namespace CleanArch.Domain;

public static class RoomErrors
{
    public const string NotFound = "Rooms.NotFound";
    public const string NameNotUnique = "Rooms.NameNotUnique";
    public const string AlreadyInactive = "Rooms.AlreadyInactive";
    public const string HasUpcomingBookings = "Rooms.HasUpcomingBookings";
}

public static class MemberErrors
{
    public const string NotFound = "Members.NotFound";
    public const string EmailNotUnique = "Members.EmailNotUnique";
}

public static class BookingErrors
{
    public const string NotFound = "Bookings.NotFound";
    public const string AlreadyCancelled = "Bookings.AlreadyCancelled";
    public const string AlreadyStarted = "Bookings.AlreadyStarted";
    public const string RoomInactive = "Bookings.RoomInactive";
    public const string StartInPast = "Bookings.StartInPast";
    public const string CapacityExceeded = "Bookings.CapacityExceeded";
    public const string Overlap = "Bookings.Overlap";
    public const string OutsideOpeningHours = "Bookings.OutsideOpeningHours";
}
