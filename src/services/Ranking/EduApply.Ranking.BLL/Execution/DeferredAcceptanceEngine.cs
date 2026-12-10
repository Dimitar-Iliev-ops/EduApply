using EduApply.Ranking.BLL.RankingInputs;
using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.Execution;
/// <summary>Applicant-proposing deferred acceptance. No database or controller dependency.</summary>
public sealed class DeferredAcceptanceEngine(IScoreCalculationService calculator, RankingPriorityComparer priority) : IRankingEngine
{
 public RankingEvaluation Calculate(RankingInput input, CancellationToken ct=default)
 {
  RankingInputValidation.Validate(input,calculator);
  var scores=new List<RankedPreference>();
  var classes=input.Classes.ToDictionary(x=>x.ClassId);
  var gradeSubjects=input.TiePolicy.GradeSubjects.ToDictionary(x=>x.ClassId,x=>x.Subject);
  foreach(var candidate in input.Candidates.OrderBy(x=>x.RegistrationNumber))
  {
   ct.ThrowIfCancellationRequested();
   foreach(var preference in candidate.Preferences.OrderBy(x=>x.Position))
   {
    var room=classes[preference.ClassId];
    if(preference.FormulaId!=room.Formula.FormulaId||preference.FormulaVersion!=room.Formula.Version) throw new RankingDataException("formula_version_mismatch");
    var used=room.Formula.Components.Select(x=>x.SubjectId).Append(room.Eligibility?.SubjectId??0).ToHashSet();
    var calculation=calculator.Calculate(new(room.Formula,new CandidateScoreContext {
     ApplicationId=candidate.ApplicationId,ApplicationRevision=candidate.ApplicationRevision,SubmissionRevision=candidate.SubmissionRevision,ClassId=room.ClassId,
     Results=candidate.Results.Where(x=>used.Contains(x.SubjectId)).ToArray(),Eligibility=room.Eligibility }),ct);
    if(!calculation.IsValid||calculation.TotalScore is null) throw new RankingDataException("invalid_candidate_score");
    var grade=gradeSubjects[room.ClassId];
    scores.Add(new(candidate.ApplicationId,candidate.RegistrationNumber,room.ClassId,preference.Position,calculation.TotalScore.Value,
     Tie(candidate,input.TiePolicy.Mathematics),Tie(candidate,input.TiePolicy.Bulgarian),Tie(candidate,grade),calculation));
   }
  }
  var eligibleScores=scores.Where(s=>s.Calculation.IsEligible).ToLookup(s=>s.ApplicationId);
  var choices=input.Candidates.ToDictionary(x=>x.ApplicationId,x=>eligibleScores[x.ApplicationId].OrderBy(s=>s.Position).ToArray());
  var next=input.Candidates.ToDictionary(x=>x.ApplicationId,_=>0);
  var held=classes.ToDictionary(x=>x.Key,_=>new SortedSet<RankedPreference>(priority));
  var assigned=new Dictionary<int,RankedPreference>();
  var queue=new Queue<int>(input.Candidates.OrderBy(x=>x.RegistrationNumber).Select(x=>x.ApplicationId));
  long proposals=0,displacements=0;
  while(queue.TryDequeue(out var candidateId))
  {
   ct.ThrowIfCancellationRequested();
   var preferences=choices[candidateId];
   while(next[candidateId]<preferences.Length)
   {
    var offer=preferences[next[candidateId]++];proposals++;
    var seats=held[offer.ClassId];var capacity=classes[offer.ClassId].AvailableCapacity;
    if(capacity==0) continue;
    if(seats.Count==capacity)
    {
     var worst=seats.Min!;
     if(priority.Compare(offer,worst)<=0) continue;
     seats.Remove(worst);assigned.Remove(worst.ApplicationId);queue.Enqueue(worst.ApplicationId);displacements++;
    }
    seats.Add(offer);assigned.Add(candidateId,offer);break;
   }
  }
  var outcomes=input.Candidates.OrderBy(x=>x.RegistrationNumber).Select(c=>assigned.TryGetValue(c.ApplicationId,out var match)
   ?new RankingOutcome(c.ApplicationId,match.ClassId,match.Position,"Assigned")
   :new RankingOutcome(c.ApplicationId,null,null,choices[c.ApplicationId].Length==0?"NoEligiblePreferences":"PreferencesExhausted")).ToArray();
  RankingInvariantVerifier.Verify(input,scores,outcomes,priority,proposals);
  return new(scores,outcomes,proposals,displacements);
 }
 private static decimal? Tie(RankingCandidateInput candidate,TieSubject subject)
 {
  var result=candidate.Results.SingleOrDefault(x=>x.SubjectId==subject.SubjectId);
  if(result is null) return null;
  if(result.Score<subject.MinimumScore||result.Score>subject.MaximumScore||decimal.Round(result.Score,4)!=result.Score) throw new RankingDataException("invalid_tie_result");
  return result.Score;
 }
}
