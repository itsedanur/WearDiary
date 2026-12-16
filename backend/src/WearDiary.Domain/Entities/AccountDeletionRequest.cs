using WearDiary.Domain.Common;
using WearDiary.Domain.Enums;

namespace WearDiary.Domain.Entities;

public sealed class AccountDeletionRequest : Entity
{
    public Guid UserId { get; private set; }
    public AccountDeletionStatus Status { get; private set; }
    public DateTimeOffset RequestedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? RetentionNotes { get; private set; }

    private AccountDeletionRequest()
    {
    }

    public static AccountDeletionRequest Request(Guid userId, DateTimeOffset utcNow, string? retentionNotes = null) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Status = AccountDeletionStatus.Pending,
        RequestedAtUtc = utcNow,
        RetentionNotes = retentionNotes
    };

    public void Complete(DateTimeOffset utcNow, string retentionNotes)
    {
        Status = AccountDeletionStatus.Completed;
        CompletedAtUtc = utcNow;
        RetentionNotes = retentionNotes;
    }
}
