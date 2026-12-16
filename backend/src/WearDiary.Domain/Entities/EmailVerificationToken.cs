using WearDiary.Domain.Common;

namespace WearDiary.Domain.Entities;

public sealed class EmailVerificationToken : Entity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public string EmailNormalized { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? UsedAtUtc { get; private set; }
    public DateTimeOffset? InvalidatedAtUtc { get; private set; }

    private EmailVerificationToken()
    {
    }

    public static EmailVerificationToken Create(
        Guid userId,
        string tokenHash,
        string emailNormalized,
        DateTimeOffset utcNow,
        DateTimeOffset expiresAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        TokenHash = tokenHash,
        EmailNormalized = emailNormalized,
        CreatedAtUtc = utcNow,
        ExpiresAtUtc = expiresAtUtc
    };

    public bool IsUsable(DateTimeOffset utcNow) =>
        !UsedAtUtc.HasValue && !InvalidatedAtUtc.HasValue && ExpiresAtUtc > utcNow;

    public void MarkUsed(DateTimeOffset utcNow) => UsedAtUtc = utcNow;

    public void Invalidate(DateTimeOffset utcNow) => InvalidatedAtUtc ??= utcNow;
}
