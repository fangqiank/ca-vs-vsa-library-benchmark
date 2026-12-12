namespace CleanArch.Domain;

public enum LoanStatus
{
    Active,
    Returned,
}

public sealed class Book(Guid id, string title, string author, int copies, decimal dailyLateFee)
{
    public Guid Id { get; private set; } = id;
    public string Title { get; private set; } = title;
    public string Author { get; private set; } = author;
    public int Copies { get; private set; } = copies;
    public decimal DailyLateFee { get; private set; } = dailyLateFee;
    public bool IsActive { get; private set; } = true;

    public void Update(string title, string author, int copies, decimal dailyLateFee)
    {
        Title = title;
        Author = author;
        Copies = copies;
        DailyLateFee = dailyLateFee;
    }

    public void Deactivate() => IsActive = false;
}

public sealed class Member(Guid id, string email, string name)
{
    public Guid Id { get; private set; } = id;
    public string Email { get; private set; } = email;
    public string Name { get; private set; } = name;
}

public sealed class Loan(Guid id, Guid bookId, Guid memberId, DateTime borrowedAt, DateTime dueAt, decimal dailyLateFee)
{
    public Guid Id { get; private set; } = id;
    public Guid BookId { get; private set; } = bookId;
    public Guid MemberId { get; private set; } = memberId;
    public DateTime BorrowedAt { get; private set; } = borrowedAt;
    public DateTime DueAt { get; private set; } = dueAt;
    public decimal DailyLateFee { get; private set; } = dailyLateFee;
    public LoanStatus Status { get; private set; } = LoanStatus.Active;
    public DateTime? ReturnedAt { get; private set; }
    public decimal Fine { get; private set; }

    public void Return(DateTime returnedAtUtc, decimal fine)
    {
        Status = LoanStatus.Returned;
        ReturnedAt = returnedAtUtc;
        Fine = fine;
    }
}
