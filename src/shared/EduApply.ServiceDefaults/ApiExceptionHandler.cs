using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace EduApply.ServiceDefaults;

public sealed class ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        // Do not log exception messages: upstream errors can contain credentials or personal data.
        logger.LogError("Unhandled API failure of type {ExceptionType}", exception.GetType().Name);
        var failure = exception as Security.ApiFailureException;
        context.Response.StatusCode = failure?.Status ?? StatusCodes.Status500InternalServerError;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = context.Response.StatusCode,
                Title = failure?.Message ?? "An unexpected error occurred.",
                Extensions = { ["code"] = failure?.Code ?? "unexpected_error" }
            }
        });
    }
}
