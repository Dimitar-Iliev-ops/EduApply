namespace EduApply.Admission.BLL.Candidates;
public sealed record ExamResultResponse(int SubjectId, string SubjectCode, string ResultType, decimal Score);
