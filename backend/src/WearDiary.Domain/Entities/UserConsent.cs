using WearDiary.Domain.Common;
using WearDiary.Domain.Enums;

namespace WearDiary.Domain.Entities;

public sealed class UserConsent : Entity
{
    public Guid UserId { get; private set; }
    public ConsentType ConsentType { get; private set; }
    public bool Granted { get; private set; }
    public string DocumentVersion { get; private set; } = string.Empty;
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public DateTimeOffset? WithdrawnAtUtc { get; private set; }

    private UserConsent()
    {
    }

    public static UserConsent Record(
        Guid userId,
        ConsentType consentType,
        bool granted,
        string documentVersion,
        DateTimeOffset utcNow) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        ConsentType = consentType,
        Granted = granted,
        DocumentVersion = documentVersion,
        RecordedAtUtc = utcNow,
        WithdrawnAtUtc = granted ? null : utcNow
    };

    public void Withdraw(DateTimeOffset utcNow)
    {
        Granted = false;
        WithdrawnAtUtc = utcNow;
    }
}
