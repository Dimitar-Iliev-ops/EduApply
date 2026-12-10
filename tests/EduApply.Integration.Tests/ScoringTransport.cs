namespace EduApply.Integration.Tests;
public sealed class ScoringTransport(AuthenticationFixture fixture,HttpMessageHandler inner) : DelegatingHandler(inner)
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)=>fixture.ScoringUnavailable
        ?Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable))
        :base.SendAsync(request,ct);
}
