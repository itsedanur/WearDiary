using WearDiary.Application.Abstractions.Auth;
using WearDiary.Application.Abstractions.Security;
using WearDiary.Application.Abstractions.Email;
using WearDiary.Infrastructure.Persistence.Stores;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WearDiary.Application.Abstractions.Clock;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Application.Abstractions.Storage;
using WearDiary.Infrastructure.Clock;
using WearDiary.Infrastructure.Persistence;
using WearDiary.Infrastructure.Storage;

namespace WearDiary.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<WearDiaryDbContext>((sp, options) =>
        {
            var resolvedConfig = sp.GetRequiredService<IConfiguration>();
            var connectionString = resolvedConfig.GetConnectionString("DefaultConnection") ?? string.Empty;

            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__ef_migrations_history", "public");
                npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            });
        });

        var storageSection = configuration.GetSection(StorageOptions.SectionName);
        services.Configure<StorageOptions>(options =>
        {
            options.ConnectionString = storageSection["ConnectionString"] ?? string.Empty;
            options.ContainerName = storageSection["ContainerName"] ?? "weardiary-media-dev";
        });

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<IDatabaseHealthChecker, DatabaseHealthChecker>();
        services.AddScoped<IMediaStorageService, AzureBlobMediaStorageService>();

        services.AddScoped<IAuthStore, EfAuthStore>();
        services.AddScoped<IUserStore, EfUserStore>();
        services.AddSingleton<IPasswordHashingService, Passwords>();
        services.AddSingleton<ITokenService, Tokens>();
        services.AddSingleton<IExternalAuthVerifier, ProviderVerifier>();
        services.AddSingleton<IEmailSender, AccountMail>();
        services.AddSingleton<IImageSanitizerService, AvatarProcessor>();
        services.AddSessions();
        return services;
    }
}
