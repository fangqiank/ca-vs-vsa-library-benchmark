using Microsoft.AspNetCore.Diagnostics;
using SharedKernel;

namespace Web.Api;

/// <summary>Maps AppExceptions to RFC 9457 ProblemDetails; title is the error code.</summary>
public sealed class AppExceptionHandler(ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        int status;
        string title;
        string? detail;
        IReadOnlyDictionary<string, string[]>? errors = null;

        switch (exception)
        {
            case ValidationAppException validation:
                status = 400;
                title = validation.Code;
                detail = validation.Detail;
                errors = validation.Errors
                    .GroupBy(e => e.Field)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());
                break;
            case AppException app:
                status = app.StatusCode;
                title = app.Code;
                detail = app.Detail;
                break;
            default:
                logger.LogError(exception, "Unhandled exception");
                status = 500;
                title = "Server failure";
                detail = "An unexpected error occurred.";
                break;
        }

        context.Response.StatusCode = status;
        var problem = new Dictionary<string, object?>
        {
            ["type"] = $"https://httpstatuses.io/{status}",
            ["title"] = title,
            ["status"] = status,
            ["detail"] = detail,
        };
        if (errors is not null)
        {
            problem["errors"] = errors;
        }

        await context.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
