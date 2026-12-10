namespace EduApply.Admission.BLL.Scoring;
public sealed record CandidateScoreContext
{
    public int? ApplicationId {get;init;}
    public long? ApplicationRevision {get;init;}
    public int? SubmissionRevision {get;init;}
    public int? ClassId {get;init;}
    public IReadOnlyList<ScoreInput> Results {get;init;}=[];
    public ScoreEligibilityDefinition? Eligibility {get;init;}
}
