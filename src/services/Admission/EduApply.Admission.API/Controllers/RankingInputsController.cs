using EduApply.Admission.BLL.RankingInputs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController,Route("internal/v1/ranking-inputs"),Authorize(Policy="admission.ranking.snapshot"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class RankingInputsController(IRankingSourceSnapshots snapshots) : ControllerBase
{
 [HttpPost] public Task<RankingSnapshotEnvelope> Create(RankingRequest request,CancellationToken ct)=>snapshots.CreateAsync(request,ct);
 [HttpGet("{id:guid}")] public Task<RankingSnapshotEnvelope> Get(Guid id,CancellationToken ct)=>snapshots.GetAsync(id,ct);
}
