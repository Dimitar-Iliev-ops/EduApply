using System.Net;
using System.Net.Mail;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
namespace EduApply.Identity.BLL.Authentication;
public sealed class PasswordResetDelivery(IConfiguration configuration, IHostEnvironment environment,
    ILogger<PasswordResetDelivery> logger) : IPasswordResetDelivery
{
    public async Task DeliverAsync(string email, string token, CancellationToken ct)
    {
        if (environment.IsDevelopment() && configuration["PasswordReset:DevelopmentOutbox"] is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            // Operator-only directory outside the web root; never served by the application.
            await File.WriteAllTextAsync(Path.Combine(directory, Guid.NewGuid() + ".json"), JsonSerializer.Serialize(new { email, token }), ct);
            return;
        }
        if (configuration["PasswordReset:Smtp:Host"] is not { Length: > 0 } host)
        {
            logger.LogWarning("Password reset delivery is disabled; no email was sent.");
            return;
        }
        using var client = new SmtpClient(host, configuration.GetValue<int?>("PasswordReset:Smtp:Port") ?? 587) { EnableSsl = true };
        client.Credentials = new NetworkCredential(configuration["PasswordReset:Smtp:Username"], configuration["PasswordReset:Smtp:Password"]);
        using var message = new MailMessage(configuration["PasswordReset:Smtp:From"]!, email,
            "EduApply password reset", "Use this single-use token within 30 minutes: " + token);
        await client.SendMailAsync(message, ct);
    }
}
