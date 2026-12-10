using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.RankingInputs;
public sealed record TieBreakRequest
{
 public int MathematicsSubjectId {get;init;}
 public int BulgarianSubjectId {get;init;}
 public IReadOnlyList<GradeTieRequest> GradeSubjects {get;init;}=[];
}
