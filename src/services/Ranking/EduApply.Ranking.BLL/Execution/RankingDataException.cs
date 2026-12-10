namespace EduApply.Ranking.BLL.Execution;
public sealed class RankingDataException(string code) : Exception(code)
{
 public string Code {get;}=code;
}
