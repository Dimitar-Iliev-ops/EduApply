using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EduApply.ServiceDefaults;

public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[HeaderName].ToString();
        var id = supplied.Length is > 0 and <= 64 && supplied.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? supplied : Guid.NewGuid().ToString("N");
        context.TraceIdentifier = id;
        context.Response.Headers[HeaderName] = id;
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id });
        await next(context);
        logger.LogInformation("HTTP {Method} {Path} returned {StatusCode}", context.Request.Method,
            context.Request.Path, context.Response.StatusCode);
    }
}
