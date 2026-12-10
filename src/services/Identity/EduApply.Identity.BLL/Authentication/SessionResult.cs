namespace EduApply.Identity.BLL.Authentication;
// Transport-only: the API writes RefreshToken to an HttpOnly cookie, never to its JSON response.
public sealed record SessionResult(AccessTokenResponse Response, string RefreshToken, DateTimeOffset RefreshExpiresUtc);
