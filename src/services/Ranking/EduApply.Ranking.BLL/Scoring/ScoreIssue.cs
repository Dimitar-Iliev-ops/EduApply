namespace EduApply.Ranking.BLL.Scoring;
public sealed record ScoreIssue(string Code,string Field,string Message,int? SubjectId=null,string Kind="Validation");
