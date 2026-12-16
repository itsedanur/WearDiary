namespace WearDiary.Application.Abstractions.Email;

public interface IEmailSender
{
    Task SendEmailVerificationAsync(
        string toEmail,
        string displayName,
        string verificationToken,
        string preferredLanguage,
        CancellationToken cancellationToken);

    Task SendPasswordResetAsync(
        string toEmail,
        string displayName,
        string resetToken,
        string preferredLanguage,
        CancellationToken cancellationToken);

    Task SendPasswordChangedNoticeAsync(
        string toEmail,
        string displayName,
        string preferredLanguage,
        CancellationToken cancellationToken);
}
