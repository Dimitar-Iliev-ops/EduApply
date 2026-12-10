using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
namespace EduApply.ServiceDefaults.Security;
public static class CertificateTrust
{
    public static RemoteCertificateValidationCallback Pinned(IEnumerable<string> pins)
    {
        var allowed = pins.Where(pin => pin.Length == 64 && pin.All(Uri.IsHexDigit)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return (_, certificate, _, errors) =>
        {
            if (errors == SslPolicyErrors.None) return true;
            if (certificate is null || errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch)
                || errors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable)) return false;
            using var parsed = X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
            return parsed.NotBefore.ToUniversalTime() <= DateTime.UtcNow && parsed.NotAfter.ToUniversalTime() > DateTime.UtcNow
                && allowed.Contains(Convert.ToHexString(SHA256.HashData(parsed.RawData)));
        };
    }
}
