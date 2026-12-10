using EduApply.Ranking.BLL.Execution;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Integration.Tests;
public sealed class RankingFaultEngine(AuthenticationFixture fixture,IRankingEngine engine) : IRankingEngine
{
 public RankingEvaluation Calculate(RankingInput input,CancellationToken ct=default)
 {
  var actual=engine.Calculate(input,ct);
  return fixture.CorruptRankingResult&&actual.Outcomes.Count>0?actual with {Outcomes=actual.Outcomes.Select((x,i)=>i==0?x with {ClassId=999999,PreferencePosition=1,Reason="Assigned"}:x).ToArray()}:actual;
 }
}
