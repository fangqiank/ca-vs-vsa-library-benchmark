namespace CleanArch.Domain;

public static class BookErrors
{
    public const string NotFound = "Books.NotFound";
    public const string TitleNotUnique = "Books.TitleNotUnique";
    public const string AlreadyInactive = "Books.AlreadyInactive";
    public const string HasActiveLoans = "Books.HasActiveLoans";
}

public static class MemberErrors
{
    public const string NotFound = "Members.NotFound";
    public const string EmailNotUnique = "Members.EmailNotUnique";
}

public static class LoanErrors
{
    public const string NotFound = "Loans.NotFound";
    public const string AlreadyReturned = "Loans.AlreadyReturned";
    public const string BookInactive = "Loans.BookInactive";
    public const string BorrowLimitExceeded = "Loans.BorrowLimitExceeded";
    public const string NoCopiesAvailable = "Loans.NoCopiesAvailable";
}
