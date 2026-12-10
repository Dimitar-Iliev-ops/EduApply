using EduApply.Admission.BLL.Candidates;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController,Authorize(Policy="Candidate"),Route("api/applications"),Route("api/v1/admission/applications")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class CandidateApplicationsController(ICandidateApplications service,ICandidateDocuments documents) : ControllerBase
{
    [HttpGet("me")] public async Task<ActionResult<PageResponse<ApplicationSummaryResponse>>> Mine([FromQuery] PageRequest query,CancellationToken ct)=>await service.MineAsync(query,ct);
    [HttpPost] public async Task<ActionResult<ApplicationResponse>> Create(CreateApplicationRequest request,CancellationToken ct)
    { var app=await service.CreateAsync(request,ct); return CreatedAtAction(nameof(Get),new { id=app.Application.Id },app); }
    [HttpGet("{id:int}")] public async Task<ActionResult<ApplicationResponse>> Get(int id,CancellationToken ct)=>await service.GetAsync(id,ct);
    [HttpPut("{id:int}")] public async Task<ActionResult<ApplicationResponse>> Update(int id,UpdateApplicationRequest request,CancellationToken ct)=>await service.UpdateAsync(id,request,ct);
    [HttpPut("{id:int}/exam-results")] public async Task<ActionResult<ApplicationResponse>> Results(int id,ReplaceExamResultsRequest request,CancellationToken ct)=>await service.ResultsAsync(id,request,ct);
    [HttpPut("{id:int}/preferences")] public async Task<ActionResult<ApplicationResponse>> Preferences(int id,ReplacePreferencesRequest request,CancellationToken ct)=>await service.PreferencesAsync(id,request,ct);
    [HttpGet("{id:int}/history")] public async Task<ActionResult<IReadOnlyList<HistoryResponse>>> History(int id,CancellationToken ct)=>Ok(await service.HistoryAsync(id,ct));
    [HttpGet("{id:int}/reviews")] public async Task<ActionResult<IReadOnlyList<EduApply.Admission.BLL.Reviews.ApplicationReviewResponse>>> Reviews(int id,CancellationToken ct)=>Ok(await service.ReviewsAsync(id,ct));
    [HttpGet("{id:int}/validation")] public async Task<ActionResult<ApplicationValidationResponse>> Validation(int id,CancellationToken ct)=>await service.ValidationAsync(id,ct);
    [HttpPost("{id:int}/submit")] public async Task<ActionResult<ApplicationResponse>> Submit(int id,SubmitApplicationRequest request,CancellationToken ct)=>await service.SubmitAsync(id,request,false,ct);
    [HttpPost("{id:int}/resubmit")] public async Task<ActionResult<ApplicationResponse>> Resubmit(int id,SubmitApplicationRequest request,CancellationToken ct)=>await service.SubmitAsync(id,request,true,ct);
    [HttpPost("{id:int}/documents"),Consumes("multipart/form-data"),RequestSizeLimit(6*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<ActionResult<ApplicationResponse>> Upload(int id,[FromForm] UploadApplicationDocumentRequest request,CancellationToken ct)
    { await using var stream=request.File.OpenReadStream(); return await documents.UploadAsync(id,request.RowVersion,request.Category,request.File.FileName,request.File.ContentType,stream,ct); }
    [HttpGet("{id:int}/documents/{documentId:guid}")]
    public async Task<IActionResult> Document(int id,Guid documentId,CancellationToken ct,bool preview=false)
    {
        var result=await documents.GetAsync(id,documentId,ct);
        Response.Headers.XContentTypeOptions="nosniff"; Response.Headers.ContentSecurityPolicy="sandbox; default-src 'none'";
        if(!preview) return File(result.Content,result.ContentType,result.FileName);
        var disposition=new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline"); disposition.SetHttpFileName(result.FileName);
        Response.Headers.ContentDisposition=disposition.ToString(); return File(result.Content,result.ContentType);
    }
    [HttpDelete("{id:int}/documents/{documentId:guid}")]
    public async Task<ActionResult<ApplicationResponse>> Remove(int id,Guid documentId,[FromBody] ApplicationRevisionRequest request,CancellationToken ct)=>await documents.RemoveAsync(id,documentId,request,ct);
}
