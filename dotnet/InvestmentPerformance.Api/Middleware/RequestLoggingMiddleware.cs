using System.Diagnostics;

namespace InvestmentPerformance.Api.Middleware;

/// <summary>
/// Logs one line per request (method, path, status, duration). ASP.NET Core already tags every log line
/// written while a request is handled with a RequestId, so that same id is returned in the X-Request-Id
/// response header: a caller can quote it when reporting a problem and it can be found in the logs.
/// </summary>
public class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public const string RequestIdHeader = "X-Request-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers[RequestIdHeader] = context.TraceIdentifier;
        long start = Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            logger.LogInformation("{Method} {Path} -> {StatusCode} ({ElapsedMs} ms)",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }
}
