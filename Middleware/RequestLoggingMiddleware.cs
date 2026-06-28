using System.Diagnostics;

namespace BalanceCheckAPI.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString("N")[..8].ToUpper();

        context.Response.Headers["X-Request-Id"] = requestId;

        _logger.LogInformation(
            "[REQ-{RequestId}] {Method} {Path}{Query} | IP={IP} | User={User}",
            requestId,
            context.Request.Method,
            context.Request.Path,
            context.Request.QueryString,
            context.Connection.RemoteIpAddress,
            context.User.Identity?.Name ?? "anonymous");

        await _next(context);

        sw.Stop();

        _logger.LogInformation(
            "[RES-{RequestId}] {StatusCode} | {ElapsedMs}ms",
            requestId, context.Response.StatusCode, sw.ElapsedMilliseconds);
    }
}

public static class RequestLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
        => app.UseMiddleware<RequestLoggingMiddleware>();
}
