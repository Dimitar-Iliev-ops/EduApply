using EduApply.Identity.BLL.Administration;
using EduApply.Identity.BLL.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Identity.API.Controllers;
[ApiController, Authorize(Policy = "Administrator")]
[Route("api/admin/users")]
[Route("api/v1/identity/admin/users")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminUsersController(IUserAdministrationService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UserPageResponse>> List(CancellationToken ct, int page = 1, int pageSize = 20, string? search = null, bool? active = null, string? role = null) =>
        await service.ListAsync(page, pageSize, search, active, ct, role);
    [HttpGet("{id}")]
    public async Task<ActionResult<UserResponse>> Get(string id, CancellationToken ct) => await service.GetAsync(id, ct);
    [HttpPost("commission")]
    public async Task<ActionResult<UserResponse>> CreateCommission(CreateCommissionRequest request, CancellationToken ct)
    { var user = await service.CreateCommissionAsync(request, ct); return CreatedAtAction(nameof(Get), new { id = user.Id }, user); }
    [HttpPut("{id}/status")]
    public async Task<IActionResult> Status(string id, SetUserStatusRequest request, CancellationToken ct)
    { await service.SetStatusAsync(id, request, ct); return NoContent(); }
    [HttpPut("{id}/role")]
    public async Task<IActionResult> Role(string id, SetUserRoleRequest request, CancellationToken ct)
    { await service.SetRoleAsync(id, request, ct); return NoContent(); }
}
