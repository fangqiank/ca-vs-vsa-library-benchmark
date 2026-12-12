namespace CleanArch.Domain;

public enum BookingStatus
{
    Confirmed,
    Cancelled,
}

public sealed class Booking(
    Guid id,
    Guid roomId,
    Guid memberId,
    DateTime start,
    DateTime end,
    int attendees,
    decimal totalPrice,
    DateTime createdAt)
{
    public Guid Id { get; private set; } = id;
    public Guid RoomId { get; private set; } = roomId;
    public Guid MemberId { get; private set; } = memberId;
    public DateTime Start { get; private set; } = start;
    public DateTime End { get; private set; } = end;
    public int Attendees { get; private set; } = attendees;
    public BookingStatus Status { get; private set; } = BookingStatus.Confirmed;
    public decimal TotalPrice { get; private set; } = totalPrice;
    public DateTime CreatedAt { get; private set; } = createdAt;
    public DateTime? CancelledAt { get; private set; }

    public void Cancel(DateTime cancelledAtUtc)
    {
        Status = BookingStatus.Cancelled;
        CancelledAt = cancelledAtUtc;
    }
}
