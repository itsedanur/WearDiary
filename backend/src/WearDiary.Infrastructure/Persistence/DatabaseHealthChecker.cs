using WearDiary.Application.Abstractions.Persistence;

namespace WearDiary.Infrastructure.Persistence;

internal sealed class DatabaseHealthChecker(WearDiaryDbContext dbContext) : IDatabaseHealthChecker
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        dbContext.Database.CanConnectAsync(cancellationToken);
}
