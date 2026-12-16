using WearDiary.Application.Abstractions.Clock;

namespace WearDiary.Infrastructure.Clock;

internal sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
