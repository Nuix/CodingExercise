using InvestmentPerformance.Api.Dtos;
using InvestmentPerformance.Api.Pricing;
using InvestmentPerformance.Api.Services;

namespace InvestmentPerformance.Api.Middleware;

/// <summary>
/// Maps every failure to the same JSON error body. Expected problems get a clear message;
/// unexpected ones are logged with the stack trace but never leak it to the caller.
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (InvestmentNotFoundException ex)
        {
            await WriteAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (PriceUnavailableException ex)
        {
            logger.LogError("Price lookup failed: {Message}", ex.Message);
            await WriteAsync(context, StatusCodes.Status503ServiceUnavailable,
                "The current price could not be retrieved. Please try again later.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Unexpected error handling {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteAsync(context, StatusCodes.Status500InternalServerError, "An unexpected error occurred.");
        }
    }

    /// <summary>Writes the standard error body. Also used for bodiless 4xx responses (unknown path, wrong method).</summary>
    public static Task WriteAsync(HttpContext context, int status, string detail)
    {
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        context.Response.Clear();
        context.Response.StatusCode = status;
        var error = new ApiError(
            status,
            ReasonPhrase(status),
            detail,
            context.Request.Path,
            DateTimeOffset.UtcNow);
        return context.Response.WriteAsJsonAsync(error);
    }

    private static string ReasonPhrase(int status) => status switch
    {
        400 => "Bad Request",
        404 => "Not Found",
        405 => "Method Not Allowed",
        500 => "Internal Server Error",
        503 => "Service Unavailable",
        _ => "Error"
    };
}
