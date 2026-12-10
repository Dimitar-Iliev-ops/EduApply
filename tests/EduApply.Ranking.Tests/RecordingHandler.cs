using System.Net;
namespace EduApply.Ranking.Tests;
public sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
{
    public int Calls { get; private set; }
    public string? Path { get; private set; }
    public string? RequestId { get; private set; }
    public string? Body { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Calls++; Path=request.RequestUri!.AbsolutePath;
        RequestId=request.Headers.TryGetValues("Idempotency-Key", out var values) ? values.Single() : null;
        Body=request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        return new HttpResponseMessage(status) {Content=System.Net.Http.Json.JsonContent.Create(new {snapshotId=Guid.Parse("63a9344e-c657-4c18-85d5-ec2fe8220a51"),version=1,sha256="hash",payloadJson="{}"})};
    }
}
