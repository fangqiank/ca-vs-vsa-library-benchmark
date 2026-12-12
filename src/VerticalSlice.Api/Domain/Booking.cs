namespace VerticalSlice.Api.Domain;

public sealed class Booking
{
    public Guid Id { get; private set; }
    public Guid RoomId { get; private set; }
    public DateTime StartUtc { get; private set; }
    public bool IsCancelled { get; private set; }

    public Booking(Guid id, Guid roomId, DateTime startUtc)
    {
        Id = id;
        RoomId = roomId;
        StartUtc = startUtc;
    }

    /// <summary>Encapsulates the business rule: a booking can only be cancelled once.</summary>
    public void Cancel()
    {
        if (IsCancelled)
        {
            throw new InvalidOperationException("Booking is already cancelled.");
        }

        IsCancelled = true;
    }
}
