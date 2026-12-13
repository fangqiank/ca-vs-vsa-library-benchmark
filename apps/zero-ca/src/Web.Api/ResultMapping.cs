using Microsoft.AspNetCore.Diagnostics;
using SharedKernel;

namespace Web.Api;

/// <summary>Maps a failed Result to the same RFC 9457 ProblemDetails shape the exception pipeline used to produce.</summary>
public static class ResultMapping
{
    public static IResult ToProblem(this Error error)
    {
        int status = error.Type switch
        {
            ErrorType.NotFound => 404,
            ErrorType.Conflict => 409,
            ErrorType.Rule => 400,
            _ => 400,
        };

        var problem = new Dictionary<string, object?>
        {
            ["type"] = $"https://httpstatuses.io/{status}",
            ["title"] = error.Code,
            ["status"] = status,
            ["detail"] = error.Detail,
        };
        if (error.FieldErrors is { Length: > 0 } fieldErrors)
        {
            problem["errors"] = fieldErrors
                .GroupBy(e => e.Field)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());
        }
        return Results.Json(problem, statusCode: status);
    }
}

/// <summary>Unexpected exceptions still become a 500 "Server failure" ProblemDetails.</summary>
public sealed class AppExceptionHandler(ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Unhandled exception");
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new Dictionary<string, object?>
        {
            ["type"] = "https://httpstatuses.io/500",
            ["title"] = "Server failure",
            ["status"] = 500,
            ["detail"] = "An unexpected error occurred.",
        }, cancellationToken);
        return true;
    }
}
