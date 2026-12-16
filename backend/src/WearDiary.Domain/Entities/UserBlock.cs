using WearDiary.Domain.Exceptions;

namespace WearDiary.Domain.Entities;

public sealed class UserBlock
{
    public Guid BlockerId { get; private set; }
    public Guid BlockedId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private UserBlock()
    {
    }

    public static UserBlock Create(Guid blockerId, Guid blockedId, DateTimeOffset utcNow)
    {
        if (blockerId == blockedId)
        {
            throw new DomainException("block.self_not_allowed", "Users cannot block themselves.");
        }

        return new UserBlock
        {
            BlockerId = blockerId,
            BlockedId = blockedId,
            CreatedAtUtc = utcNow
        };
    }
}
