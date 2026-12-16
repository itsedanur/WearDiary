using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using WearDiary.Application.Abstractions.Email;

namespace WearDiary.Infrastructure;

internal sealed class AccountMail(IConfiguration config) : IEmailSender
{
    public Task SendEmailVerificationAsync(string toEmail, string displayName, string verificationToken, string preferredLanguage, CancellationToken cancellationToken) =>
        Send(toEmail, preferredLanguage == "tr" ? "E-postanı doğrula" : "Verify your email", verificationToken, cancellationToken);
    public Task SendPasswordResetAsync(string toEmail, string displayName, string resetToken, string preferredLanguage, CancellationToken cancellationToken) =>
        Send(toEmail, preferredLanguage == "tr" ? "Şifreni sıfırla" : "Reset your password", resetToken, cancellationToken);
    public Task SendPasswordChangedNoticeAsync(string toEmail, string displayName, string preferredLanguage, CancellationToken cancellationToken) =>
        Send(toEmail, preferredLanguage == "tr" ? "Şifren değiştirildi" : "Password changed", null, cancellationToken);

    private async Task Send(string to, string subject, string? code, CancellationToken ct)
    {
        var mail = new MimeMessage { Subject = "WearDiary · " + subject, Body = new TextPart("plain") { Text = subject + "\n\n" + code } };
        mail.From.Add(new MailboxAddress("WearDiary", config["Email:FromAddress"] ?? "no-reply@weardiary.local"));
        mail.To.Add(new MailboxAddress("", to));
        using var smtp = new SmtpClient { Timeout = 10000 };
        var host = config["Email:SmtpHost"] ?? "localhost";
        var security = config.GetValue("Email:UseSsl", false) ? SecureSocketOptions.SslOnConnect :
            host is "localhost" or "127.0.0.1" or "mailpit" ? SecureSocketOptions.None : SecureSocketOptions.StartTls;
        await smtp.ConnectAsync(host, config.GetValue("Email:SmtpPort", 1025), security, ct);
        if (config["Email:Username"] is { Length: > 0 } username)
            await smtp.AuthenticateAsync(username, config["Email:Password"] ?? throw new InvalidOperationException(), ct);
        await smtp.SendAsync(mail, ct);
        await smtp.DisconnectAsync(true, ct);
    }
}
