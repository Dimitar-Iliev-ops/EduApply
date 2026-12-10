namespace EduApply.Admission.BLL.Scoring;
public sealed record ApplicationScorePreviewResponse(int ApplicationId,long ApplicationRevision,string RowVersion,int? SubmissionRevision,string InputSource,IReadOnlyList<ClassScorePreviewResponse> Classes);
