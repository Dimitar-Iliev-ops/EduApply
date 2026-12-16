using System.Diagnostics;
using EduApply.Ranking.BLL.Execution;
using EduApply.Ranking.BLL.RankingInputs;
using EduApply.Ranking.BLL.Scoring;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace EduApply.Ranking.Tests;

public sealed class RankingLoadInvariantTests(ITestOutputHelper output)
{
    [Fact]
    public void SyntheticCohortPreservesCapacityAndStabilityUnderHeavyCompetition()
    {
        const int candidates = 1200;
        const int classes = 16;
        const int preferences = 6;
        var random = new Random(1414);
        var baseline = RankingFixtureData.Worked();
        var rooms = Enumerable.Range(10, classes)
            .Select(id => RankingFixtureData.Room(id, id % 4 == 0 ? 0 : 20 + id % 7, id % 2 + 1,
                id % 2 == 0 ? "WeightedExams" : "NormalizedWeightedExams")).ToArray();
        var cohort = Enumerable.Range(1, candidates).Select(id =>
        {
            // Repeated score buckets create ties and overlapping first choices.
            var applicant = RankingFixtureData.Candidate(id, id, random.Next(5) * 100, random.Next(5) * 100);
            var order = rooms.OrderBy(_ => random.Next()).Take(preferences)
                .Select((room, index) => new RankingPreferenceInput(room.ClassId, index + 1, room.Formula.FormulaId!.Value, room.Formula.Version));
            return applicant with { Preferences = order.ToArray() };
        }).ToArray();
        var input = baseline with
        {
            Candidates = cohort, Classes = rooms,
            TiePolicy = baseline.TiePolicy with { GradeSubjects = rooms.Select(room => new ClassGradeTie(room.ClassId, new(3, "GRADE", "Grade", 2, 6))).ToArray() },
        };
        using var services = new ServiceCollection().AddScoreCalculation().BuildServiceProvider();
        var comparer = new RankingPriorityComparer();
        var engine = new DeferredAcceptanceEngine(services.GetRequiredService<IScoreCalculationService>(), comparer);
        _ = engine.Calculate(baseline);
        var watch = Stopwatch.StartNew();
        var result = engine.Calculate(input);
        watch.Stop();
        output.WriteLine($"Engine only, 1200 candidates, 16 classes, 7200 preferences: {watch.Elapsed.TotalMilliseconds:F2} ms, " +
            $"{result.ProposalCount} proposals, {result.DisplacementCount} displacements.");

        var outcomes = result.Outcomes.ToDictionary(item => item.ApplicationId);
        Assert.Equal(candidates, outcomes.Count);
        Assert.Contains(result.Outcomes, item => item.Reason == "PreferencesExhausted");
        Assert.True(result.ProposalCount <= candidates * preferences);
        var scores = result.Scores.ToDictionary(item => (item.ApplicationId, item.ClassId));
        var assignment = result.Outcomes.Where(item => item.ClassId.HasValue)
            .ToLookup(item => item.ClassId!.Value, item => scores[(item.ApplicationId, item.ClassId!.Value)]);
        foreach (var room in rooms)
            Assert.InRange(assignment[room.ClassId].Count(), 0, room.AvailableCapacity);

        var capacities = rooms.ToDictionary(room => room.ClassId, room => room.AvailableCapacity);
        foreach (var score in result.Scores.Where(item => item.Calculation.IsEligible))
        {
            var current = outcomes[score.ApplicationId];
            if (current.PreferencePosition is int position && position <= score.Position) continue;
            var occupants = assignment[score.ClassId];
            Assert.Equal(capacities[score.ClassId], occupants.Count());
            Assert.All(occupants, occupant => Assert.True(comparer.Compare(occupant, score) > 0));
        }

        Assert.Equal(result.Outcomes, engine.Calculate(input with { Candidates = cohort.Reverse().ToArray(), Classes = rooms.Reverse().ToArray() }).Outcomes);
    }
}
