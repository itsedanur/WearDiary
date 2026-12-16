namespace WearDiary.Application.Abstractions.Persistence;

public interface IDatabaseHealthChecker
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
