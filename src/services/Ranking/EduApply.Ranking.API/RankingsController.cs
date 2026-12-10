using EduApply.Ranking.BLL.Management;
using EduApply.Ranking.BLL.RankingInputs;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Ranking.API;
[ApiController,Route("api/rankings"),Route("api/v1/ranking/rankings"),Authorize(Roles="Administrator"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class RankingsController(IRankingManagement rankings) : ControllerBase
{
 [HttpPost("validate")] public Task<RankingValidationResponse> Validate(RankingRequest request,CancellationToken ct)=>rankings.ValidateAsync(request,ct);
 [HttpPost("execute")] public Task<RankingRunResponse> Execute(RankingRequest request,CancellationToken ct)=>rankings.ExecuteAsync(request,ct);
 [HttpGet] public Task<PageResponse<RankingRunResponse>> List([FromQuery] RankingQuery query,CancellationToken ct)=>rankings.ListAsync(query,ct);
 [HttpGet("{id:guid}")] public Task<RankingDetailsResponse> Get(Guid id,CancellationToken ct)=>rankings.DetailsAsync(id,ct);
 [HttpGet("{id:guid}/results")] public Task<PageResponse<RankingResultResponse>> Results(Guid id,[FromQuery] RankingResultsQuery query,CancellationToken ct)=>rankings.ResultsAsync(id,query,ct);
 [HttpGet("{id:guid}/classes")] public Task<IReadOnlyList<RankingClassResponse>> Classes(Guid id,CancellationToken ct)=>rankings.ClassesAsync(id,ct);
 [HttpGet("{id:guid}/statistics")] public Task<RankingStatisticsResponse> Statistics(Guid id,CancellationToken ct)=>rankings.StatisticsAsync(id,ct);
 [HttpPost("{id:guid}/publish")] public Task<RankingRunResponse> Publish(Guid id,PublishRankingRequest request,CancellationToken ct)=>rankings.PublishAsync(id,request,ct);
}
