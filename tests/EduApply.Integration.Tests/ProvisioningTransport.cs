namespace EduApply.Integration.Tests;
public sealed class ProvisioningTransport(AuthenticationFixture fixture, HttpMessageHandler inner) : DelegatingHandler(inner)
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => fixture.AdmissionUnavailable
        ? Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable)) : base.SendAsync(request, ct);
}
