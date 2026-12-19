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
                var accountService = scope.ServiceProvider.GetRequiredService<UserAccountService>();
                await accountService.ResumePendingDeletionsAsync(stoppingToken);
                logger.LogDebug("Account deletion worker cycle completed.");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                logger.LogError(error, "Account deletion worker cycle failed without exposing account data.");
            }
        }
    }
}
