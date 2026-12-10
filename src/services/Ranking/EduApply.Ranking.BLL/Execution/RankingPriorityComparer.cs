namespace EduApply.Ranking.BLL.Execution;
/// <summary>Positive means higher priority. Registration numbers are unique immutable source values.</summary>
public sealed class RankingPriorityComparer : IComparer<RankedPreference>
{
 public static IReadOnlyList<string> Criteria=>["TotalScoreDescending","MathematicsDescending","BulgarianDescending","ClassGradeDescending","RegistrationNumberAscending"];
 public int Compare(RankedPreference? x, RankedPreference? y)
 {
  ArgumentNullException.ThrowIfNull(x); ArgumentNullException.ThrowIfNull(y);
  int result=x.Score.CompareTo(y.Score);
  if(result==0) result=Nullable.Compare(x.Mathematics,y.Mathematics);
  if(result==0) result=Nullable.Compare(x.Bulgarian,y.Bulgarian);
  if(result==0) result=Nullable.Compare(x.Grade,y.Grade);
  if(result==0) result=y.RegistrationNumber.CompareTo(x.RegistrationNumber);
  return result;
 }
}
