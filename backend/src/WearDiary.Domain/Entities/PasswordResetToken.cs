using WearDiary.Domain.Common;

namespace WearDiary.Domain.Entities;

public sealed class PasswordResetToken : Entity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? UsedAtUtc { get; private set; }
    public DateTimeOffset? InvalidatedAtUtc { get; private set; }

    private PasswordResetToken()
    {
    }

    public static PasswordResetToken Create(
        Guid userId,
        string tokenHash,
        DateTimeOffset utcNow,
        DateTimeOffset expiresAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        TokenHash = tokenHash,
        CreatedAtUtc = utcNow,
        ExpiresAtUtc = expiresAtUtc
    };

    public bool IsUsable(DateTimeOffset utcNow) =>
        !UsedAtUtc.HasValue && !InvalidatedAtUtc.HasValue && ExpiresAtUtc > utcNow;

    public void MarkUsed(DateTimeOffset utcNow) => UsedAtUtc = utcNow;

    public void Invalidate(DateTimeOffset utcNow) => InvalidatedAtUtc ??= utcNow;
}
