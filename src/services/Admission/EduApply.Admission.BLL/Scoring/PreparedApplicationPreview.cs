namespace EduApply.Admission.BLL.Scoring;
internal sealed record PreparedApplicationPreview(int ApplicationId,long Revision,string RowVersion,int? SubmissionRevision,string Source,IReadOnlyList<(int ClassId,string Name,int Position)> Classes,ScorePreviewBatchRequest Request);
