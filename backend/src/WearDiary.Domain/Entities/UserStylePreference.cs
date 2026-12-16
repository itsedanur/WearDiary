using WearDiary.Domain.Common;
using WearDiary.Domain.Enums;

namespace WearDiary.Domain.Entities;

public sealed class UserStylePreference : Entity
{
    public Guid UserId { get; private set; }
    public StylePreferenceCategory Category { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private UserStylePreference()
    {
    }

    public static UserStylePreference Create(
        Guid userId,
        StylePreferenceCategory category,
        string value,
        DateTimeOffset utcNow) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Category = category,
        Value = value.Trim(),
        CreatedAtUtc = utcNow
    };
}
