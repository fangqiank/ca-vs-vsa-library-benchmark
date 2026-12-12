namespace SharedKernel;

/// <summary>Base for errors that map to an RFC 9457 ProblemDetails response.</summary>
public abstract class AppException(int statusCode, string code, string? detail = null)
    : Exception(detail ?? code)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
    public string? Detail { get; } = detail;
}

/// <summary>400 Validation.General with an errors array.</summary>
public sealed class ValidationAppException(IReadOnlyList<(string Field, string Message)> errors)
    : AppException(400, "Validation.General", "One or more validation errors occurred.")
{
    public IReadOnlyList<(string Field, string Message)> Errors { get; } = errors;
}

/// <summary>404 with a {Feature}.NotFound code.</summary>
public sealed class NotFoundAppException(string code) : AppException(404, code);

/// <summary>409 state conflict with a specific code.</summary>
public sealed class ConflictAppException(string code, string? detail = null) : AppException(409, code, detail);

/// <summary>400 business rule violation with a specific code.</summary>
public sealed class BusinessRuleAppException(string code, string? detail = null) : AppException(400, code, detail);
