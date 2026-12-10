using EduApply.Admission.BLL.Scoring;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed record RankingTiePolicy
{
 public string Version {get;init;}="ScoreMathBulgarianGradeRegistration-v1";
 public IReadOnlyList<string> OrderedCriteria {get;init;}=["TotalScoreDescending","MathematicsDescending","BulgarianDescending","ClassGradeDescending","RegistrationNumberAscending"];
 public string MissingOptional {get;init;}="RankBelowPresent";
 public TieSubject Mathematics {get;init;}=null!;
 public TieSubject Bulgarian {get;init;}=null!;
 public IReadOnlyList<ClassGradeTie> GradeSubjects {get;init;}=[];
}
