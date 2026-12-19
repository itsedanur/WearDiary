using WearDiary.Domain.Enums;

namespace WearDiary.Application.Abstractions.Auth;

public sealed record VerifiedExternalIdentity(
    ExternalAuthProvider Provider,
    string Subject,
    string? Email,
    bool EmailVerified,
    bool IsPrivateRelayEmail,
    string? FirstName,
    string? LastName,
    DateTime IssuedAtUtc);

public interface IExternalAuthVerifier
{
    bool IsConfigured(ExternalAuthProvider provider);
    Task<VerifiedExternalIdentity> VerifyGoogleAsync(
        string idToken,
        CancellationToken cancellationToken);

    Task<VerifiedExternalIdentity> VerifyAppleAsync(
        string identityToken,
        string? rawNonce,
        CancellationToken cancellationToken);
}
