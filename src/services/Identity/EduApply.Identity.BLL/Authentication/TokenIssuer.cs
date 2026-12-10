using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using EduApply.Identity.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
namespace EduApply.Identity.BLL.Authentication;
public sealed class TokenIssuer(IConfiguration configuration)
{
    public AccessTokenResponse Issue(ApplicationUser user, UserResponse response, Guid session)
    {
        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(configuration["Signing:PrivateKeyBase64"]
            ?? throw new InvalidOperationException("Identity signing credentials are not configured.")), out _);
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(5);
        var claims = new List<Claim> { new("sub", user.Id), new("sv", user.AuthVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new("sid", session.ToString()), new("jti", Guid.NewGuid().ToString()) };
        claims.AddRange(response.Roles.Select(role => new Claim("role", role)));
        var jwt = new JwtSecurityToken(configuration["Authentication:Issuer"], configuration["Authentication:Audience"],
            claims, now.UtcDateTime, expires.UtcDateTime, new SigningCredentials(new RsaSecurityKey(rsa) { CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false } }, SecurityAlgorithms.RsaSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(jwt), expires, response);
    }
    public static string NewRefresh() => Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
}
