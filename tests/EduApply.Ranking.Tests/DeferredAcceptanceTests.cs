using EduApply.Ranking.BLL.Execution;
using EduApply.Ranking.BLL.RankingInputs;
using EduApply.Ranking.BLL.Scoring;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Ranking.Tests;
public sealed class DeferredAcceptanceTests
{
 private static IRankingEngine Engine() {
  var services=new ServiceCollection().AddScoreCalculation().BuildServiceProvider();
  return new DeferredAcceptanceEngine(services.GetRequiredService<IScoreCalculationService>(),new RankingPriorityComparer());
 }
 [Fact] public void WorkedExampleDisplacesCandidateOneUsingDifferentClassFormulaScores()
 {
  var input=RankingFixtureData.Worked();var result=Engine().Calculate(input);
  Assert.Equal(20,result.Outcomes.Single(x=>x.ApplicationId==1).ClassId);Assert.Equal(10,result.Outcomes.Single(x=>x.ApplicationId==2).ClassId);
  Assert.Equal(new[]{400m,450m,420m,390m},result.Scores.Select(x=>x.Score));Assert.Equal(1,result.DisplacementCount);Assert.Equal(3,result.ProposalCount);
 }
 [Fact] public void EmptyCohortAndEmptyClassesTerminate()
 {
  var input=RankingFixtureData.Worked() with {Candidates=[],Classes=[],TiePolicy=RankingFixtureData.Worked().TiePolicy with {GradeSubjects=[]}};
  var result=Engine().Calculate(input);Assert.Empty(result.Outcomes);Assert.Equal(0,result.ProposalCount);
 }
 [Fact] public void SingleCandidateReceivesFirstChoiceAndZeroCapacityExhaustsPreferences()
 {
  var input=RankingFixtureData.Worked();input=input with {Candidates=[input.Candidates[0]]};Assert.Equal(10,Engine().Calculate(input).Outcomes[0].ClassId);
  var result=Engine().Calculate(input with {Classes=input.Classes.Select(c=>c with {AvailableCapacity=0}).ToArray()});Assert.Null(result.Outcomes[0].ClassId);Assert.Equal(2,result.ProposalCount);
 }
 [Fact] public void CapacityOneLeavesLowerPriorityApplicantsUnassigned()
 {
  var input=RankingFixtureData.Worked();var candidates=Enumerable.Range(1,5).Select(id=>RankingFixtureData.Candidate(id,id,100+id,200)).ToArray();
  var result=Engine().Calculate(input with {Candidates=candidates});Assert.Equal(2,result.Outcomes.Count(x=>x.ClassId.HasValue));Assert.Equal(3,result.Outcomes.Count(x=>x.Reason=="PreferencesExhausted"));
 }
 [Fact] public void AcademicThresholdExcludesOnlyThatPreferenceAndRetainsBreakdown()
 {
  var input=RankingFixtureData.Worked();var room=input.Classes[0] with {Eligibility=new(1,"MATH",0,500,410)};
  var result=Engine().Calculate(input with {Classes=[room,input.Classes[1]]});var score=result.Scores.Single(x=>x.ApplicationId==1&&x.ClassId==10);
  Assert.False(score.Calculation.IsEligible);Assert.Equal(400,score.Score);Assert.Equal(20,result.Outcomes.Single(x=>x.ApplicationId==1).ClassId);
 }
 [Fact] public void EntirelyAcademicallyIneligibleApplicantHasExplicitUnassignedReason()
 {
  var input=RankingFixtureData.Worked();var rooms=input.Classes.Select(c=>c with {Eligibility=new(1,"MATH",0,500,499)}).ToArray();
  Assert.All(Engine().Calculate(input with {Classes=rooms}).Outcomes,x=>Assert.Equal("NoEligiblePreferences",x.Reason));
 }
 [Theory][InlineData("Draft")][InlineData("Submitted")][InlineData("UnderReview")][InlineData("ReturnedForCorrection")]
 public void EveryUnapprovedStateIsRejected(string status)
 {
  var input=RankingFixtureData.Worked();Assert.Throws<RankingDataException>(()=>Engine().Calculate(input with {Candidates=[input.Candidates[0] with {Status=status}]}));
 }
 [Fact] public void MissingRequiredScoreAndFormulaVersionMismatchNeverBecomeZero()
 {
  var input=RankingFixtureData.Worked();var candidate=input.Candidates[0];
  Assert.Equal("invalid_candidate_score",Assert.Throws<RankingDataException>(()=>Engine().Calculate(input with {Candidates=[candidate with {Results=[]}]})).Code);
  Assert.Equal("formula_version_mismatch",Assert.Throws<RankingDataException>(()=>Engine().Calculate(input with {Candidates=[candidate with {Preferences=[new(10,1,10,2)]}]})).Code);
 }
 [Fact] public void DuplicateRegistrationNumbersAndUnknownClassesAreRejected()
 {
  var input=RankingFixtureData.Worked();Assert.Throws<RankingDataException>(()=>Engine().Calculate(input with {Candidates=[input.Candidates[0],input.Candidates[1] with {RegistrationNumber=1}]}));
  Assert.Throws<RankingDataException>(()=>Engine().Calculate(input with {Candidates=[input.Candidates[0] with {Preferences=[new(999,1,999,1)]}]}));
 }
 [Fact] public void SubsequentStagesAndUnsupportedPolicyAreRejected()
 {
  var input=RankingFixtureData.Worked();Assert.Equal("unsupported_stage_policy",Assert.Throws<RankingDataException>(()=>Engine().Calculate(input with {StageSequence=2})).Code);
  Assert.Throws<RankingDataException>(()=>Engine().Calculate(input with {TiePolicy=input.TiePolicy with {MissingOptional="Zero"}}));
 }
 [Theory][InlineData(0)][InlineData(1)][InlineData(2)][InlineData(3)][InlineData(4)][InlineData(5)][InlineData(6)][InlineData(7)][InlineData(8)][InlineData(9)]
 public void PermutedInputsRemainDeterministicCapacitySafeUniqueAndWithoutBlockingPreferences(int seed)
 {
  var random=new Random(seed);var original=RankingFixtureData.Worked();
  var candidates=Enumerable.Range(1,30).Select(id=>RankingFixtureData.Candidate(id,id,random.Next(501),random.Next(501),random.Next(20001,60001)/10000m)).Select(c=>random.Next(2)==0?c:c with {Preferences=[new(20,1,20,1),new(10,2,10,1)]}).ToArray();
  var input=original with {Candidates=candidates,Classes=original.Classes.Select(c=>c with {AvailableCapacity=5}).ToArray()};
  var first=Engine().Calculate(input);var shuffled=Engine().Calculate(input with {Candidates=candidates.OrderBy(_=>random.Next()).ToArray(),Classes=input.Classes.Reverse().ToArray()});
  Assert.Equal(first.Outcomes,shuffled.Outcomes);Assert.Equal(10,first.Outcomes.Count(x=>x.ClassId.HasValue));Assert.Equal(30,first.Outcomes.Select(x=>x.ApplicationId).Distinct().Count());
  var comparer=new RankingPriorityComparer();
  foreach(var room in input.Classes) Assert.True(first.Outcomes.Count(x=>x.ClassId==room.ClassId)<=room.AvailableCapacity);
  foreach(var score in first.Scores.Where(x=>x.Calculation.IsEligible)) {
   var outcome=first.Outcomes.Single(x=>x.ApplicationId==score.ApplicationId);if(outcome.PreferencePosition.HasValue&&outcome.PreferencePosition<=score.Position) continue;
   var occupants=first.Outcomes.Where(x=>x.ClassId==score.ClassId).Select(o=>first.Scores.Single(s=>s.ApplicationId==o.ApplicationId&&s.ClassId==score.ClassId)).ToArray();
   Assert.Equal(input.Classes.Single(x=>x.ClassId==score.ClassId).AvailableCapacity,occupants.Length);Assert.All(occupants,other=>Assert.True(comparer.Compare(other,score)>0));
  }
  Assert.True(first.ProposalCount<=first.Scores.Count);
 }
 [Theory][InlineData(0)][InlineData(1)][InlineData(2)][InlineData(3)][InlineData(4)]
 public void OneComparatorAppliesAllFiveLevelsInOrder(int level)
 {
  var calculation=Engine().Calculate(RankingFixtureData.Worked()).Scores[0];var low=calculation with {Score=100,Mathematics=80,Bulgarian=70,Grade=5,RegistrationNumber=2};
  var high=level switch {0=>low with {Score=101,Mathematics=0},1=>low with {Mathematics=81,Bulgarian=0},2=>low with {Bulgarian=71,Grade=2},3=>low with {Grade=6,RegistrationNumber=99},_=>low with {RegistrationNumber=1}};
  Assert.True(new RankingPriorityComparer().Compare(high,low)>0);Assert.True(new RankingPriorityComparer().Compare(low,high)<0);
 }
 [Fact] public void MissingOptionalTieIsBelowPresentAndFinalRegistrationOrderIsStable()
 {
  var input=RankingFixtureData.Worked();var candidates=new[]{RankingFixtureData.Candidate(1,1,400,400),RankingFixtureData.Candidate(2,2,400,400,2)};
  var result=Engine().Calculate(input with {Candidates=candidates});Assert.Equal(10,result.Outcomes.Single(x=>x.ApplicationId==2).ClassId);
  var tied=Engine().Calculate(input with {Candidates=candidates.Select(x=>x with {Results=x.Results.Where(s=>s.SubjectId!=3).ToArray()}).Reverse().ToArray()});Assert.Equal(10,tied.Outcomes.Single(x=>x.ApplicationId==1).ClassId);
 }
 [Fact] public void InvalidEligibilityConfigurationIsRejectedEvenWithoutCandidates()
 {
  var input=RankingFixtureData.Worked();var room=input.Classes[0] with {Eligibility=new(1,"MATH",0,500,600)};
  Assert.Equal("invalid_class_eligibility",Assert.Throws<RankingDataException>(()=>Engine().Calculate(input with {Candidates=[],Classes=[room,input.Classes[1]]})).Code);
 }

 [Fact] public void NullClassGradeEntryIsReportedAsInvalidTieConfiguration()
 {
  var input = RankingFixtureData.Worked();
  var policy = input.TiePolicy with { GradeSubjects = [null!, input.TiePolicy.GradeSubjects[1]] };
  var error = Assert.Throws<RankingDataException>(() => Engine().Calculate(input with { TiePolicy = policy }));
  Assert.Equal("invalid_grade_tie_configuration", error.Code);
 }

}
