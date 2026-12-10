using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EduApply.ServiceDefaults;

public static class InternalApiTransport
{
    public static IServiceCollection AddInternalClient<TInterface, TClient>(this IServiceCollection services,
        Microsoft.Extensions.Configuration.IConfiguration configuration, string name)
        where TInterface : class where TClient : class, TInterface
    {
        services.AddOptions<InternalApiOptions>(name).Bind(configuration.GetSection($"InternalApis:{name}"))
            .ValidateDataAnnotations()
            .Validate(o => o.BaseAddress is { IsAbsoluteUri: true } && o.BaseAddress.Scheme == "https"
                && o.BaseAddress.AbsolutePath == "/" && string.IsNullOrEmpty(o.BaseAddress.UserInfo)
                && string.IsNullOrEmpty(o.BaseAddress.Query) && string.IsNullOrEmpty(o.BaseAddress.Fragment),
                "An HTTPS origin without embedded credentials is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.BearerToken), "A scoped service credential is required.");
        services.AddHttpContextAccessor();
        services.AddTransient<InternalCorrelationHandler>();
        services.AddHttpClient<TInterface, TClient>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptionsMonitor<InternalApiOptions>>().Get(name);
            client.BaseAddress = options.BaseAddress;
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.BearerToken);
        }).ConfigurePrimaryHttpMessageHandler(provider =>
        {
            var settings = provider.GetRequiredService<IOptionsMonitor<InternalApiOptions>>().Get(name);
            var handler = new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, UseCookies = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) };
            if (!string.IsNullOrWhiteSpace(settings.ServerCertificateSha256))
                handler.SslOptions.RemoteCertificateValidationCallback = Security.CertificateTrust.Pinned([settings.ServerCertificateSha256]);
            return handler;
        }).AddHttpMessageHandler<InternalCorrelationHandler>().RedactLoggedHeaders(["Authorization"]);
        // Intentionally no automatic retries, especially for provisioning/snapshot/preview POSTs.
        return services;
    }

    public static async Task<TResponse> SendAsync<TResponse>(HttpClient client, HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        using (request)
        using (var response = await client.SendAsync(request, cancellationToken))
        {
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken)
                ?? throw new HttpRequestException("The internal API returned an empty payload.");
        }
    }
}
