using EduApply.Identity.BLL.Authentication;
using EduApply.ServiceDefaults.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Identity.API.Controllers;
[ApiController, Route("internal/v1")]
public sealed class InternalIdentityController(IIdentityInternalService identities, IAccessSessionValidator sessions) : ControllerBase
{
    [HttpGet("identities/{subjectId}"), Authorize(Policy = "identity.users.lookup")]
    public async Task<ActionResult<IdentityLookupResponse>> Identity(string subjectId, CancellationToken ct)
    { var result = await identities.LookupAsync(subjectId, ct); return result is null ? NotFound() : result; }
    [HttpGet("session-status/{subjectId}/{version:int}/{sessionId:guid}"), Authorize(Policy = "identity.sessions.read")]
    public async Task<ActionResult<SessionStatusResponse>> Session(string subjectId, int version, Guid sessionId, CancellationToken ct) =>
        new SessionStatusResponse(await sessions.IsValidAsync(subjectId, version, sessionId, ct));
}
