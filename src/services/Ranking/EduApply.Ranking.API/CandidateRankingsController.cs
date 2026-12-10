using EduApply.Ranking.BLL.Management;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Ranking.API;
[ApiController,Route("api/rankings/me"),Route("api/v1/ranking/rankings/me"),Authorize(Roles="Candidate"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class CandidateRankingsController(IRankingManagement rankings) : ControllerBase
{
 [HttpGet] public Task<PageResponse<PublishedOutcomeResponse>> Mine([FromQuery] RankingQuery query,CancellationToken ct)=>rankings.MineAsync(query,ct);
}
