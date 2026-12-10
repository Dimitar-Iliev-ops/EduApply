namespace EduApply.Admission.BLL.Scoring;
public sealed record ScoreFormulaComponentDefinition(int SubjectId,string SubjectCode,string SubjectName,string ResultType,decimal MinimumScore,decimal MaximumScore,int Sequence,decimal Coefficient,bool IsRequired=true);
