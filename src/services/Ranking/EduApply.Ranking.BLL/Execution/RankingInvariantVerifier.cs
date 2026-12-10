using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Execution;
public static class RankingInvariantVerifier
{
 public static void Verify(RankingInput input,IReadOnlyList<RankedPreference> scores,IReadOnlyList<RankingOutcome> outcomes,RankingPriorityComparer priority,long proposals)
 {
  void Require(bool condition) {if(!condition) throw new RankingDataException("ranking_invariant_failed");}
  Require(outcomes.Count==input.Candidates.Count&&outcomes.Select(x=>x.ApplicationId).Distinct().Count()==outcomes.Count);
  var matches=outcomes.ToDictionary(x=>x.ApplicationId);var holds=input.Classes.ToDictionary(c=>c.ClassId,_=>new SortedSet<RankedPreference>(priority));
  var classes=input.Classes.ToDictionary(c=>c.ClassId);
  var lookup=scores.ToDictionary(s=>(s.ApplicationId,s.ClassId));
  foreach(var result in outcomes.Where(x=>x.ClassId.HasValue))
  {
   Require(lookup.TryGetValue((result.ApplicationId,result.ClassId!.Value),out var score)&&score.Calculation.IsEligible&&result.PreferencePosition==score.Position);
   holds[result.ClassId!.Value].Add(score!);
  }
  foreach(var room in input.Classes) Require(holds[room.ClassId].Count<=room.AvailableCapacity);
  foreach(var score in scores.Where(x=>x.Calculation.IsEligible))
  {
   var assigned=matches[score.ApplicationId];
   if(assigned.PreferencePosition.HasValue&&assigned.PreferencePosition<=score.Position) continue;
   var room=classes[score.ClassId];var held=holds[score.ClassId];
   Require(held.Count==room.AvailableCapacity&&(held.Count==0||priority.Compare(score,held.Min!)<=0));
  }
  Require(proposals<=scores.Count(x=>x.Calculation.IsEligible));
 }
}
