using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Integration.Tests;
// Discovered only in test hosts, never in the shipped services.
[ApiController, Route("test/session"), Authorize(Policy = "Candidate")]
public sealed class AuthenticationProbeController : ControllerBase
{
    [HttpGet] public IActionResult Get() => Ok(new { subject = User.FindFirst("sub")!.Value });
}
