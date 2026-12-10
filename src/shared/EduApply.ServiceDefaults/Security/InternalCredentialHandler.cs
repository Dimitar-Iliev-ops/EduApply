using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
namespace EduApply.ServiceDefaults.Security;

public sealed class InternalCredentialHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder, IConfiguration configuration)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "InternalService";
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var value = Request.Headers.Authorization.ToString();
        if (!value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) || value.Length is < 40 or > 2048)
            return Task.FromResult(AuthenticateResult.NoResult());
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value[7..]));
        foreach (var credential in configuration.GetSection("InternalAuthentication:Credentials").GetChildren())
        {
            var expected = credential["Sha256"];
            if (expected?.Length != 64 || !expected.All(Uri.IsHexDigit)) continue;
            if (!CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(expected))) continue;
            var claims = new List<Claim> { new("client_id", credential["ClientId"] ?? "") };
            claims.AddRange(credential.GetSection("Scopes").GetChildren().Select(scope => new Claim("scope", scope.Value!)));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
        }
        return Task.FromResult(AuthenticateResult.Fail("Invalid internal service credential."));
    }
}
