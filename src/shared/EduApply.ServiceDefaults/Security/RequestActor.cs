using Microsoft.AspNetCore.Http;
namespace EduApply.ServiceDefaults.Security;
public sealed class RequestActor(IHttpContextAccessor accessor) : IRequestActor
{
    public string SubjectId => accessor.HttpContext?.User.FindFirst("sub")?.Value
        ?? throw new ApiFailureException(401, "authentication_required", "Authentication is required.");
    public void RequireRole(string role)
    {
        _ = SubjectId;
        if (accessor.HttpContext?.User.IsInRole(role) != true)
            throw new ApiFailureException(403, "permission_denied", "The operation is not permitted.");
    }
    public void RequireScope(string scope)
    {
        if (accessor.HttpContext?.User.HasClaim("scope", scope) != true)
            throw new ApiFailureException(403, "forbidden", "The required service permission is missing.");
    }
}
