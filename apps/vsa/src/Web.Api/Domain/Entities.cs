namespace Web.Api.Domain;

public enum BookingStatus
{
    Confirmed,
    Cancelled,
}

public sealed class Room(Guid id, string name, int capacity, decimal hourlyRate)
{
    public Guid Id { get; private set; } = id;
    public string Name { get; private set; } = name;
    public int Capacity { get; private set; } = capacity;
    public decimal HourlyRate { get; private set; } = hourlyRate;
    public bool IsActive { get; private set; } = true;

    public void Update(string name, int capacity, decimal hourlyRate)
    {
        Name = name;
        Capacity = capacity;
        HourlyRate = hourlyRate;
    }

    public void Deactivate() => IsActive = false;
}

public sealed class Member(Guid id, string email, string name)
{
    public Guid Id { get; private set; } = id;
    public string Email { get; private set; } = email;
    public string Name { get; private set; } = name;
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

    public void Cancel(DateTime cancelledAt)
    {
        Status = BookingStatus.Cancelled;
        CancelledAt = cancelledAt;
    }
}
