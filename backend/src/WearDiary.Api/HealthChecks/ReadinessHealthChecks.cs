using Microsoft.Extensions.Diagnostics.HealthChecks;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Application.Abstractions.Storage;

namespace WearDiary.Api.HealthChecks;

public sealed class DatabaseHealthCheck(IDatabaseHealthChecker checker) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var healthy = await checker.CanConnectAsync(cancellationToken);
        return healthy
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
    }
}

public sealed class StorageHealthCheck(IMediaStorageService storageService) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var healthy = await storageService.IsHealthyAsync(cancellationToken);
        return healthy
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
    }
}
