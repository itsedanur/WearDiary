using WearDiary.Domain.Common;
using WearDiary.Domain.Enums;

namespace WearDiary.Domain.Entities;

public sealed class ExternalLogin : Entity
{
    public Guid UserId { get; private set; }
    public ExternalAuthProvider Provider { get; private set; }
    public string ProviderSubject { get; private set; } = string.Empty;
    public string? ProviderEmail { get; private set; }
    public bool IsPrivateRelayEmail { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private ExternalLogin()
    {
    }

    public static ExternalLogin Create(
        Guid userId,
        ExternalAuthProvider provider,
        string providerSubject,
        string? providerEmail,
        bool isPrivateRelayEmail,
        DateTimeOffset utcNow) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Provider = provider,
        ProviderSubject = providerSubject.Trim(),
        ProviderEmail = providerEmail?.Trim().ToLowerInvariant(),
        IsPrivateRelayEmail = isPrivateRelayEmail,
        CreatedAtUtc = utcNow
    };
}
