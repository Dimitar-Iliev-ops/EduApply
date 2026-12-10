using EduApply.Admission.BLL.Scoring;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed record TieBreakRequest
{
 public int MathematicsSubjectId {get;init;}
 public int BulgarianSubjectId {get;init;}
 public IReadOnlyList<GradeTieRequest> GradeSubjects {get;init;}=[];
}
