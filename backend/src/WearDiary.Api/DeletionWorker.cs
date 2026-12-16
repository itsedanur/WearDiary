using WearDiary.Application.Features.Users;

internal sealed class DeletionWorker(IServiceScopeFactory scopes, ILogger<DeletionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<UserAccountService>().ResumePendingDeletionsAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError("Account erasure retry failed ({FailureType})", error.GetType().Name);
            }
        }
    }
}
