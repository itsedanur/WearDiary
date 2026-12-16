using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Testcontainers.PostgreSql;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Infrastructure;
using WearDiary.Infrastructure.Persistence;

namespace WearDiary.Infrastructure.Tests;

public sealed class PostgreSqlConnectivityTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine")
        .WithDatabase("weardiary_test")
        .WithUsername("weardiary_test")
        .WithPassword(Guid.NewGuid().ToString("N"))
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    private sealed class DictionaryConfiguration(IDictionary<string, string?> values) : IConfiguration
    {
        public string? this[string key]
        {
            get => values.TryGetValue(key, out var val) ? val : null;
            set => values[key] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];
        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);
        public IConfigurationSection GetSection(string key) => new Section(key, this);

        private sealed class Section(string path, DictionaryConfiguration root) : IConfigurationSection
        {
            public string? this[string key]
            {
                get => root[$"{path}:{key}"];
                set => root[$"{path}:{key}"] = value;
            }

            public string Key => path.Contains(':') ? path[(path.LastIndexOf(':') + 1)..] : path;
            public string Path => path;
            public string? Value
            {
                get => root[path];
                set => root[path] = value;
            }

            public IEnumerable<IConfigurationSection> GetChildren() => [];
            public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);
            public IConfigurationSection GetSection(string key) => new Section($"{path}:{key}", root);
        }
    }

    [Fact]
    public async Task CanConnectToRealPostgreSql18Database()
    {
        var config = new DictionaryConfiguration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString()
        });

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddLogging();
        services.AddInfrastructure(config);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var checker = scope.ServiceProvider.GetRequiredService<IDatabaseHealthChecker>();
        var dbContext = scope.ServiceProvider.GetRequiredService<WearDiaryDbContext>();

        Assert.True(await checker.CanConnectAsync(CancellationToken.None));
        Assert.True(dbContext.Database.IsNpgsql());
    }
}
