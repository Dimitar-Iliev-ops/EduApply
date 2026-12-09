using Microsoft.AspNetCore.Http;

namespace EduApply.ServiceDefaults;

public sealed class InternalCorrelationHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Remove(CorrelationIdMiddleware.HeaderName);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName,
            accessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N"));
        return base.SendAsync(request, cancellationToken);
    }
}
