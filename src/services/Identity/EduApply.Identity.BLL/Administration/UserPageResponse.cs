using EduApply.Identity.BLL.Authentication;
namespace EduApply.Identity.BLL.Administration;
public sealed record UserPageResponse(IReadOnlyList<UserResponse> Items, long Total, int Page, int PageSize);
