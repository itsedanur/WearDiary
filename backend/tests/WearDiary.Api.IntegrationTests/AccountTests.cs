using DotNet.Testcontainers.Builders;
using SkiaSharp;
using WearDiary.Infrastructure.Storage;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WearDiary.Application.Abstractions.Email;
using WearDiary.Application.Features.Auth;
using WearDiary.Infrastructure.Persistence;

namespace WearDiary.Api.IntegrationTests;

public sealed class AccountTests(PostgreSqlTestFixture postgres) : IClassFixture<PostgreSqlTestFixture>, IAsyncLifetime
{
    private sealed class Inbox : IEmailSender
    {
        public readonly ConcurrentDictionary<string, string> Codes = new(StringComparer.OrdinalIgnoreCase);
        public Task SendEmailVerificationAsync(string to, string name, string code, string lang, CancellationToken ct)
        {
            Codes[to] = code;
            return Task.CompletedTask;
        }
        public Task SendPasswordResetAsync(string to, string name, string code, string lang, CancellationToken ct) =>
            SendEmailVerificationAsync(to, name, code, lang, ct);
        public Task SendPasswordChangedNoticeAsync(string to, string name, string lang, CancellationToken ct) => Task.CompletedTask;
    }

    private readonly Inbox inbox = new();
    private WebApplicationFactory<Program> factory = null!;
    private const string Auth = "/api/v1/auth/";
    private const string Users = "/api/v1/users/";
    private const string Me = Users + "me";
    private readonly string password = "Aa7" + Guid.NewGuid().ToString("N");

    public async Task InitializeAsync()
    {
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = postgres.Container.GetConnectionString(),
                ["OAuth:Google:ClientId"] = "",
                ["OAuth:Apple:ClientId"] = "",
                ["Jwt:SigningKey"] = key
            }));
            builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(inbox));
        });
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<WearDiaryDbContext>().Database.MigrateAsync();
    }
    public Task DisposeAsync() => factory.DisposeAsync().AsTask();

    private RegisterRequest Registration(string name) => new(name + "@example.org", password, "Ada", null, name, true, true);
    private static async Task<AuthSessionResponse> Session(HttpClient client, HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var session = (await response.Content.ReadFromJsonAsync<AuthSessionResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return session;
    }
    private async Task<AuthSessionResponse> Create(HttpClient client, string name)
    {
        var body = Registration(name);
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync(Auth + "register", body)).StatusCode);
        var verify = new { token = inbox.Codes[body.Email] };
        (await client.PostAsJsonAsync(Auth + "verify-email", verify)).EnsureSuccessStatusCode();
        Assert.False((await client.PostAsJsonAsync(Auth + "verify-email", verify)).IsSuccessStatusCode);
        return await Session(client, await client.PostAsJsonAsync(Auth + "login", new LoginRequest(body.Email, password)));
    }

    [Fact]
    public async Task RegistrationRaceAndCredentials()
    {
        using var client = factory.CreateClient();
        var account = Registration("raceuser");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Auth + "register", account with { Password = "weak" })).StatusCode);
        var pair = await Task.WhenAll(client.PostAsJsonAsync(Auth + "register", account),
            client.PostAsJsonAsync(Auth + "register", account with { Email = account.Email.ToUpperInvariant(), Username = "another" }));
        Assert.All(pair, r => Assert.Equal(HttpStatusCode.Accepted, r.StatusCode));
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<WearDiaryDbContext>().Users;
        var row = await users.SingleAsync(u => u.EmailNormalized == account.Email);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(Auth + "register",
            account with { Email = "second@example.org", Username = row.Username.ToUpperInvariant() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Auth + "login", new LoginRequest(account.Email, password + "x"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Auth + "login", new LoginRequest(account.Email, password))).StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RefreshReuseInvalidatesFamily(bool concurrent)
    {
        using var client = factory.CreateClient();
        var login = await Create(client, concurrent ? "paralleluser" : "rotationuser");
        Task<HttpResponseMessage> Refresh() => client.PostAsJsonAsync(Auth + "refresh", new { login.RefreshToken });
        var pair = concurrent ? await Task.WhenAll(Refresh(), Refresh()) : [await Refresh(), await Refresh()];
        var winner = await Session(client, Assert.Single(pair, r => r.IsSuccessStatusCode));
        Assert.Single(pair, r => r.StatusCode == HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Me)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Auth + "refresh", new { winner.RefreshToken })).StatusCode);
    }

    [Fact]
    public async Task ProfileExportAndAllDeviceRevocation()
    {
        using var first = factory.CreateClient();
        using var other = factory.CreateClient();
        var user = await Create(first, "exportuser");
        var otherLogin = await Session(other, await other.PostAsJsonAsync(Auth + "login", new LoginRequest(user.User.Username, password)));
        (await first.PatchAsJsonAsync(Me, new { displayName = "Studio", city = "Paris" })).EnsureSuccessStatusCode();
        (await first.PatchAsJsonAsync(Me + "/settings", new { preferredLanguage = "tr", timezoneId = "Europe/Istanbul" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await first.PatchAsJsonAsync(Me + "/privacy", new { profileVisibility = 44 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await first.PatchAsJsonAsync(Me + "/onboarding", new { currentStep = 44 })).StatusCode);
        (await first.PostAsync(Me + "/onboarding/complete", null)).EnsureSuccessStatusCode();
        var snapshot = await first.GetFromJsonAsync<JsonElement>("/api/v1/account/export");
        var profile = snapshot.GetProperty("profile");
        Assert.True(profile.GetProperty("onboardingCompleted").GetBoolean());
        Assert.Equal("Studio", profile.GetProperty("displayName").GetString());
        Assert.Equal("Europe/Istanbul", profile.GetProperty("settings").GetProperty("timezoneId").GetString());
        Assert.False(profile.TryGetProperty("passwordHash", out _));
        Assert.Equal(3, snapshot.GetProperty("consents").GetArrayLength());
        (await first.PostAsync(Auth + "logout-all", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync(Me)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync(Me)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.PostAsJsonAsync(Auth + "refresh", new { otherLogin.RefreshToken })).StatusCode);
    }

    [Fact]
    public async Task PasswordChangeRevokesAndUnverifiedResendIsGeneric()
    {
        using var client = factory.CreateClient();
        var body = Registration("resenduser");
        (await client.PostAsJsonAsync(Auth + "register", body)).EnsureSuccessStatusCode();
        var code = inbox.Codes[body.Email];
        var known = await client.PostAsJsonAsync(Auth + "resend-verification", new { body.Email });
        var unknown = await client.PostAsJsonAsync(Auth + "resend-verification", new { email = "missing@example.org" });
        Assert.Equal(unknown.StatusCode, known.StatusCode);
        Assert.Equal(await unknown.Content.ReadAsStringAsync(), await known.Content.ReadAsStringAsync());
        Assert.True(code == inbox.Codes[body.Email]);
        (await client.PostAsJsonAsync(Auth + "verify-email", new { token = code })).EnsureSuccessStatusCode();
        await Session(client, await client.PostAsJsonAsync(Auth + "login", new LoginRequest(body.Email, password)));
        (await client.PostAsJsonAsync(Me + "/change-password", new { currentPassword = password, newPassword = password + "z" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Me)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Auth + "login", new LoginRequest(body.Email, password))).StatusCode);
    }

    [Fact]
    public async Task PrivacyAndBlocks()
    {
        using var a = factory.CreateClient();
        using var b = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await a.GetAsync(Me)).StatusCode);
        var first = await Create(a, "firstuser");
        var second = await Create(b, "seconduser");
        Assert.False((await a.GetAsync(Users + "seconduser")).IsSuccessStatusCode);
        foreach (var client in new[] { a, b })
            (await client.PatchAsJsonAsync(Me + "/privacy", new { profileVisibility = 3 })).EnsureSuccessStatusCode();
        var profile = await a.GetFromJsonAsync<JsonElement>(Users + "seconduser");
        Assert.False(profile.TryGetProperty("email", out _));
        Assert.False(profile.TryGetProperty("settings", out _));
        Assert.False((await a.PostAsync(Users + first.User.Id + "/block", null)).IsSuccessStatusCode);
        var block = Users + second.User.Id + "/block";
        (await a.PostAsync(block, null)).EnsureSuccessStatusCode();
        Assert.False((await a.PostAsync(block, null)).IsSuccessStatusCode);
        Assert.False((await a.GetAsync(Users + "seconduser")).IsSuccessStatusCode);
        Assert.False((await b.GetAsync(Users + "firstuser")).IsSuccessStatusCode);
        (await a.DeleteAsync(block)).EnsureSuccessStatusCode();
        (await b.GetAsync(Users + "firstuser")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task OnboardingResetLogoutAndDeletion()
    {
        using var client = factory.CreateClient();
        var session = await Create(client, "lifecycle");
        var path = Me + "/onboarding";
        (await client.PatchAsJsonAsync(path, new { currentStep = 2, stylePreferences = new[] { "Classic" } })).EnsureSuccessStatusCode();
        Assert.Equal(2, (await client.GetFromJsonAsync<JsonElement>(path)).GetProperty("currentStep").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(Me + "/avatar", new ByteArrayContent([1, 2, 3]))).StatusCode);
        var email = session.User.Email;
        (await client.PostAsJsonAsync(Auth + "forgot-password", new { email })).EnsureSuccessStatusCode();
        var reset = new { token = inbox.Codes[email], newPassword = password + "2" };
        (await client.PostAsJsonAsync(Auth + "reset-password", reset)).EnsureSuccessStatusCode();
        Assert.False((await client.PostAsJsonAsync(Auth + "reset-password", reset)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Me)).StatusCode);
        Task<HttpResponseMessage> Login() => client.PostAsJsonAsync(Auth + "login", new LoginRequest(email, reset.newPassword));
        var next = await Session(client, await Login());
        (await client.PostAsJsonAsync(Auth + "logout", new { next.RefreshToken })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Me)).StatusCode);
        await Session(client, await Login());
        using var deletion = new HttpRequestMessage(HttpMethod.Delete, Me)
        {
            Content = JsonContent.Create(new { confirmationText = "DELETE", currentPassword = reset.newPassword })
        };
        (await client.SendAsync(deletion)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Me)).StatusCode);
        Assert.False((await Login()).IsSuccessStatusCode);
    }

    [Fact]
    public async Task LimitRepeatedAttempts()
    {
        using var client = factory.CreateClient();
        for (var i = 0; i < 10; i++)
            await client.PostAsJsonAsync(Auth + "login", new { });
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync(Auth + "login", new { })).StatusCode);
    }
    [Fact]
    public async Task MissingProvidersStayUnavailable()
    {
        using var client = factory.CreateClient();
        var flags = await client.GetFromJsonAsync<ProviderAvailability>(Auth + "providers");
        Assert.Equal(new ProviderAvailability(false, false), flags);
        Assert.Equal(HttpStatusCode.ServiceUnavailable,
            (await client.PostAsJsonAsync(Auth + "google", new { idToken = "not-a-real-token" })).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable,
            (await client.PostAsJsonAsync(Auth + "apple", new { idToken = "not-a-real-token", rawNonce = "nonce" })).StatusCode);
    }

    [Fact]
    public async Task DisabledUserCannotLoginRefreshOrAccessExistingSession()
    {
        using var client = factory.CreateClient();
        var login = await Create(client, "disableduser");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WearDiaryDbContext>();
        var user = await db.Users.SingleAsync(u => u.Id == login.User.Id);
        user.Disable(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Me)).StatusCode);
        var attempt = await client.PostAsJsonAsync(Auth + "login", new LoginRequest(user.Email, password));
        Assert.Equal(HttpStatusCode.Forbidden, attempt.StatusCode);
        var rotation = await client.PostAsJsonAsync(Auth + "refresh", new { login.RefreshToken });
        Assert.Contains(rotation.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
    }

    [Fact]
    public async Task AvatarRequiresLiveAuthorizationAndDeletionRemovesBothObjects()
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        await using var storage = new ContainerBuilder("mcr.microsoft.com/azure-storage/azurite:3.38.0")
            .WithEnvironment("AZURITE_ACCOUNTS", "wdtest:" + key)
            .WithCommand("azurite-blob", "--blobHost", "0.0.0.0", "--skipApiVersionCheck")
            .WithPortBinding(10000, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(10000)).Build();
        await storage.StartAsync();
        var connection = $"DefaultEndpointsProtocol=http;AccountName=wdtest;AccountKey={key};BlobEndpoint=http://{storage.Hostname}:{storage.GetMappedPublicPort(10000)}/wdtest;";
        await using var mediaFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.PostConfigure<StorageOptions>(options =>
            {
                options.ConnectionString = connection;
                options.ContainerName = "avatars";
            })));
        using var owner = mediaFactory.CreateClient();
        using var viewer = mediaFactory.CreateClient();
        using var guest = mediaFactory.CreateClient();
        var first = await Create(owner, "avatarowner");
        var second = await Create(viewer, "avatarviewer");
        using var bitmap = new SKBitmap(96, 96);
        bitmap.Erase(SKColors.Ivory);
        using var image = bitmap.Encode(SKEncodedImageFormat.Png, 95);
        using var content = new ByteArrayContent(image.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        (await owner.PostAsync(Me + "/avatar", content)).EnsureSuccessStatusCode();
        async Task<string> Link() => (await owner.GetFromJsonAsync<JsonElement>(Me)).GetProperty("avatarUrl").GetString()!;
        async Task SetPrivacy(int level) =>
            (await owner.PatchAsJsonAsync(Me + "/privacy", new { profileVisibility = level })).EnsureSuccessStatusCode();
        var original = await Link();
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(original)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(original)).StatusCode);
        foreach (var level in new[] { 1, 2, 0 })
        {
            await SetPrivacy(level);
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(await Link())).StatusCode);
        }
        await SetPrivacy(3);
        var shared = await Link();
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(original)).StatusCode);
        var readable = await viewer.GetAsync(shared);
        Assert.True(readable.Headers.CacheControl?.NoStore);
        readable.EnsureSuccessStatusCode();
        var block = Users + second.User.Id + "/block";
        (await owner.PostAsync(block, null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(await Link())).StatusCode);
        (await owner.DeleteAsync(block)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(shared)).StatusCode);
        var current = await Link();
        (await viewer.GetAsync(current)).EnsureSuccessStatusCode();
        var blobs = new Azure.Storage.Blobs.BlobContainerClient(connection, "avatars");
        Assert.Equal(2, blobs.GetBlobs().Count());
        using var deletion = new HttpRequestMessage(HttpMethod.Delete, Me)
        {
            Content = JsonContent.Create(new { confirmationText = "DELETE", currentPassword = password })
        };
        (await owner.SendAsync(deletion)).EnsureSuccessStatusCode();
        Assert.Empty(blobs.GetBlobs());
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync(current)).StatusCode);
        Assert.Contains((await viewer.GetAsync(current)).StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.PostAsJsonAsync(Auth + "refresh", new { first.RefreshToken })).StatusCode);
    }
}
