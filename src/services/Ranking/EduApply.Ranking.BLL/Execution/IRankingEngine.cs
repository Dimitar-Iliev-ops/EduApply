using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Execution;
public interface IRankingEngine
{
 RankingEvaluation Calculate(RankingInput input, CancellationToken ct=default);
}
