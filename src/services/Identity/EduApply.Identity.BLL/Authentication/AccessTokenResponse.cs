namespace EduApply.Identity.BLL.Authentication;
public sealed record AccessTokenResponse(string AccessToken, DateTimeOffset ExpiresUtc, UserResponse User);
