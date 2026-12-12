namespace AcceptanceTests.Infrastructure;

public sealed record BookDto(Guid Id, string Title, string Author, int Copies, decimal DailyLateFee, bool IsActive);

public sealed record MemberDto(Guid Id, string Email, string Name);

public sealed record LoanDto(
    Guid Id,
    Guid BookId,
    Guid MemberId,
    DateTime BorrowedAt,
    DateTime DueAt,
    DateTime? ReturnedAt,
    string Status,
    decimal Fine);

public sealed record CirculationDto(
    Guid BookId,
    DateOnly From,
    DateOnly To,
    int LoanCount,
    int ActiveLoans,
    decimal TotalFines);

public sealed record ProblemDto(int? Status, string? Title, string? Detail);
