using WearDiary.Domain.Common;

namespace WearDiary.Domain.Entities;

public sealed class RefreshToken : Entity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public Guid FamilyId { get; private set; }
    public string? DeviceName { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevokedReason { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }

    private RefreshToken()
    {
    }

    public static RefreshToken Issue(
        Guid userId,
        string tokenHash,
        Guid familyId,
        string? deviceName,
        DateTimeOffset utcNow,
        DateTimeOffset expiresAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        TokenHash = tokenHash,
        FamilyId = familyId,
        DeviceName = string.IsNullOrWhiteSpace(deviceName) ? null : deviceName.Trim()[..Math.Min(deviceName.Trim().Length, 120)],
        CreatedAtUtc = utcNow,
        ExpiresAtUtc = expiresAtUtc
    };

    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsExpired(DateTimeOffset utcNow) => ExpiresAtUtc <= utcNow;
    public bool IsActive(DateTimeOffset utcNow) => !IsRevoked && !IsExpired(utcNow);

    public void Rotate(Guid replacedByTokenId, DateTimeOffset utcNow)
    {
        RevokedAtUtc = utcNow;
        RevokedReason = "Rotated";
        ReplacedByTokenId = replacedByTokenId;
    }

    public void Revoke(string reason, DateTimeOffset utcNow)
    {
        if (RevokedAtUtc.HasValue)
        {
            return;
        }
        RevokedAtUtc = utcNow;
        RevokedReason = reason;
    }
}
