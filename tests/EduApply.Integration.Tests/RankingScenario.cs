using System.Text.Json;
namespace EduApply.Integration.Tests;
public sealed record RankingScenario((int Campaign,int Stage,int Exam,int Grade,int[] Classes) Graph,int Bulgarian,IReadOnlyList<HttpClient> Candidates,IReadOnlyList<JsonElement> Applications) : IDisposable
{
 public void Dispose() {foreach(var client in Candidates) client.Dispose();}
}
