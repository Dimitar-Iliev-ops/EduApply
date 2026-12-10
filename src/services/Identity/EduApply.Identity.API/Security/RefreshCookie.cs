namespace EduApply.Identity.API.Security;
public static class RefreshCookie
{
    public const string Name = "__Host-EduApply.Refresh";
    private static CookieOptions Options(DateTimeOffset? expires = null) => new()
    { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/", Expires = expires, IsEssential = true };
    public static void Set(HttpResponse response, string token, DateTimeOffset expires) => response.Cookies.Append(Name, token, Options(expires));
    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options());
}
