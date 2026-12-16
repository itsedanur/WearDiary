using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using WearDiary.Application.Abstractions.Storage;
using WearDiary.Application.Features.System.GetSystemVersion;

namespace WearDiary.Api.IntegrationTests;

public sealed class PostgreSqlTestFixture : IAsyncLifetime
{
    public PostgreSqlContainer Container { get; } = new PostgreSqlBuilder("postgres:18-alpine")
        .WithDatabase("weardiary_api_test")
        .WithUsername("weardiary_test")
        .WithPassword(Guid.NewGuid().ToString("N"))
        .Build();

    public Task InitializeAsync() => Container.StartAsync();

    public Task DisposeAsync() => Container.DisposeAsync().AsTask();
}

public sealed class ApiFoundationIntegrationTests(PostgreSqlTestFixture dbFixture)
    : IClassFixture<PostgreSqlTestFixture>
{
    private abstract class HealthOnlyStorage : IMediaStorageService
    {
        public abstract Task<bool> IsHealthyAsync(CancellationToken cancellationToken);
        public Task UploadPrivateAsync(string storageKey, byte[] content, string contentType, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<StoredMediaObject?> OpenReadPrivateAsync(string storageKey, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteIfExistsAsync(string storageKey, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class HealthyStubStorage : HealthOnlyStorage
    {
        public override Task<bool> IsHealthyAsync(CancellationToken cancellationToken) => Task.FromResult(true);
    }

    private sealed class UnhealthyStubStorage : HealthOnlyStorage
    {
        public override Task<bool> IsHealthyAsync(CancellationToken cancellationToken) => Task.FromResult(false);
    }

    private WebApplicationFactory<Program> CreateFactory(
        string environment,
        bool storageHealthy = true)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = dbFixture.Container.GetConnectionString(),
                    ["Storage:ConnectionString"] = "UseDevelopmentStorage=true"
                });
            });
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IMediaStorageService>();
                services.AddScoped<IMediaStorageService>(_ =>
                    storageHealthy ? new HealthyStubStorage() : new UnhealthyStubStorage());
            });
        });
    }

    [Fact]
    public async Task HealthLive_ReturnsHealthyWithoutSensitiveInformation()
    {
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
        Assert.DoesNotContain("Host=", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Password", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task HealthReady_ReturnsHealthyWhenDatabaseAndStorageAreAvailable()
    {
        await using var factory = CreateFactory("Production", storageHealthy: true);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task HealthReady_Returns503MinimalJson_WhenStorageIsUnavailable()
    {
        await using var factory = CreateFactory("Production", storageHealthy: false);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("Unhealthy", doc.RootElement.GetProperty("status").GetString());
        Assert.DoesNotContain("ConnectionString", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SystemVersion_ReturnsV1ContractWithCorrelationAndSecurityHeaders()
    {
        await using var factory = CreateFactory("Development");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-ID", "phase1-test-corr-id");

        var response = await client.GetAsync("/api/v1/system/version");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("phase1-test-corr-id", response.Headers.GetValues("X-Correlation-ID").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());

        var payload = await response.Content.ReadFromJsonAsync<SystemVersionDto>();
        Assert.NotNull(payload);
        Assert.Equal("WearDiary.Api", payload.Service);
        Assert.Equal("v1", payload.ApiVersion);
        Assert.Equal("Development", payload.Environment);
    }

    [Fact]
    public async Task OpenApi_IsEnabledInDevelopment_AndDisabledInProduction()
    {
        await using var devFactory = CreateFactory("Development");
        using var devClient = devFactory.CreateClient();
        var devResponse = await devClient.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, devResponse.StatusCode);

        await using var prodFactory = CreateFactory("Production");
        using var prodClient = prodFactory.CreateClient();
        var prodResponse = await prodClient.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.NotFound, prodResponse.StatusCode);
    }
}
