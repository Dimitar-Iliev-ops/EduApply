using EduApply.Admission.BLL.Reviews;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController,Authorize(Policy="CommissionMember"),Route("api/commission"),Route("api/v1/admission/commission")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class CommissionController(ICommissionReviews reviews) : ControllerBase
{
    [HttpGet("scope-options")]
    public async Task<ActionResult<IReadOnlyList<ReviewScopeResponse>>> ScopeOptions(CancellationToken ct)
        => Ok(await reviews.ScopeOptionsAsync(ct));

    [HttpGet("dashboard")] public async Task<ActionResult<CommissionDashboardResponse>> Dashboard([FromQuery] CommissionDashboardRequest query,CancellationToken ct)=>await reviews.DashboardAsync(query,ct);
    [HttpGet("applications")] public async Task<ActionResult<PageResponse<CommissionQueueItemResponse>>> Queue([FromQuery] CommissionQueueRequest query,CancellationToken ct)=>await reviews.QueueAsync(query,ct);
    [HttpGet("applications/{id:int}")] public async Task<ActionResult<ReviewDetailsResponse>> Get(int id,CancellationToken ct)=>await reviews.GetAsync(id,ct);
    [HttpPost("applications/{id:int}/start-review")] public async Task<ActionResult<ReviewDetailsResponse>> Start(int id,StartReviewRequest request,CancellationToken ct)=>await reviews.StartAsync(id,request,ct);
    [HttpPost("applications/{id:int}/approve")] public async Task<ActionResult<ReviewDetailsResponse>> Approve(int id,ApproveReviewRequest request,CancellationToken ct)=>await reviews.ApproveAsync(id,request,ct);
    [HttpPost("applications/{id:int}/return")] public async Task<ActionResult<ReviewDetailsResponse>> Return(int id,ReturnReviewRequest request,CancellationToken ct)=>await reviews.ReturnAsync(id,request,ct);
    [HttpGet("applications/{id:int}/reviews")] public async Task<ActionResult<IReadOnlyList<ApplicationReviewResponse>>> History(int id,CancellationToken ct)=>Ok(await reviews.ReviewsAsync(id,ct));
    [HttpGet("applications/{id:int}/documents/{documentId:guid}")]
    public async Task<IActionResult> Document(int id,Guid documentId,CancellationToken ct,int? submissionRevision=null,bool preview=false)
    {
        var result=await reviews.DocumentAsync(id,documentId,submissionRevision,ct);
        Response.Headers.XContentTypeOptions="nosniff";Response.Headers.ContentSecurityPolicy="sandbox; default-src 'none'";
        if(!preview) return File(result.Content,result.ContentType,result.FileName);
        var disposition=new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");disposition.SetHttpFileName(result.FileName);
        Response.Headers.ContentDisposition=disposition.ToString();return File(result.Content,result.ContentType);
    }
}
