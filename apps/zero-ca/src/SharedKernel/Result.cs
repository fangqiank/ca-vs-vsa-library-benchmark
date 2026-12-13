namespace SharedKernel;

public enum ErrorType { Validation, NotFound, Conflict, Rule }

/// <summary>A typed error carried by a failed Result; mapped to ProblemDetails at the edge.</summary>
public sealed record Error(string Code, ErrorType Type, string? Detail = null, (string Field, string Message)[]? FieldErrors = null)
{
    public static Error NotFound(string code) => new(code, ErrorType.NotFound);
    public static Error Conflict(string code, string? detail = null) => new(code, ErrorType.Conflict, detail);
    public static Error Rule(string code, string? detail = null) => new(code, ErrorType.Rule, detail);
    public static Error Validation(IReadOnlyList<(string Field, string Message)> errors) =>
        new("Validation.General", ErrorType.Validation, "One or more validation errors occurred.", errors.ToArray());
}

public class Result
{
    public bool IsSuccess { get; }
    public Error Error { get; }

    protected Result(Error error) { IsSuccess = false; Error = error; }
    protected Result() { IsSuccess = true; Error = default!; }

    public static Result Success() => new();
    public static Result Failure(Error error) => new(error);
    public static implicit operator Result(Error error) => new(error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;
    private Result(T value) : base() => _value = value;
    private Result(Error error) : base(error) => _value = default;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Cannot read Value of a failed Result ({Error.Code}).");

    public static implicit operator Result<T>(T value) => new(value);
    public static implicit operator Result<T>(Error error) => new(error);
}
