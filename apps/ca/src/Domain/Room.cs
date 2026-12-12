namespace CleanArch.Domain;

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
