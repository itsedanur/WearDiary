using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using WearDiary.Application.Abstractions.Security;
using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;
using WearDiary.Infrastructure.Persistence;

namespace WearDiary.Infrastructure;

internal sealed class Passwords : IPasswordHashingService
{
    private readonly PasswordHasher<User> hasher = new();
    private readonly string dummy = new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());
    public void PerformDummyVerification(string password) => hasher.VerifyHashedPassword(null!, dummy, password);
    public string HashPassword(User user, string plainPassword) => hasher.HashPassword(user, plainPassword);
    public bool VerifyPassword(User user, string hashedPassword, string providedPassword) =>
        hasher.VerifyHashedPassword(user, hashedPassword, providedPassword) != PasswordVerificationResult.Failed;
}

internal sealed class Tokens(IConfiguration config) : ITokenService
{
    public TimeSpan AccessTokenLifetime => TimeSpan.FromMinutes(Math.Clamp(config.GetValue("Jwt:AccessTokenMinutes", 15), 1, 30));
    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(Math.Clamp(config.GetValue("Jwt:RefreshTokenDays", 30), 1, 90));
    public string GenerateOpaqueToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48));
    public string HashToken(string rawToken) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
    private string Issuer => config["Jwt:Issuer"] ?? "WearDiary";
    private string Audience => config["Jwt:Audience"] ?? "weardiary-mobile";
    private SymmetricSecurityKey Key
    {
        get
        {
            var secret = config["Jwt:SigningKey"];
            if (secret is not { Length: >= 32 } || secret.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("JWT signing key unavailable");
            return new(Encoding.UTF8.GetBytes(secret));
        }
    }

    public string CreateAccessToken(User user, Guid familyId) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer, Audience = Audience, Expires = DateTime.UtcNow.Add(AccessTokenLifetime),
            SigningCredentials = new(Key, SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(), ["ver"] = user.TokenVersion, ["sid"] = familyId.ToString()
            }
        });

    public TokenValidationParameters Validation() => new()
    {
        ValidIssuer = Issuer, ValidAudience = Audience, ValidateLifetime = true,
        ValidateIssuerSigningKey = true, ValidateIssuer = true, ValidateAudience = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256], ClockSkew = TimeSpan.FromSeconds(10),
        IssuerSigningKeyResolver = (_, _, _, _) => [Key]
    };
}

internal static class Sessions
{
    internal static void AddSessions(this IServiceCollection services)
    {
        services.AddAuthorization();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<ITokenService>((options, tokens) =>
            {
                options.MapInboundClaims = false;
                options.IncludeErrorDetails = false;
                options.TokenValidationParameters = ((Tokens)tokens).Validation();
                options.Events.OnTokenValidated = async context =>
                {
                    var principal = context.Principal!;
                    var db = context.HttpContext.RequestServices.GetRequiredService<WearDiaryDbContext>();
                    if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var id)
                        || !Guid.TryParse(principal.FindFirst("sid")?.Value, out var family)
                        || !int.TryParse(principal.FindFirst("ver")?.Value, out var version)
                        || !await db.Users.AnyAsync(u => u.Id == id && u.TokenVersion == version &&
                            u.EmailVerified && u.Status == AccountStatus.Active &&
                            db.RefreshTokens.Any(t => t.UserId == id && t.FamilyId == family &&
                                t.RevokedAtUtc == null && t.ExpiresAtUtc > DateTimeOffset.UtcNow), context.HttpContext.RequestAborted))
                        context.Fail("Inactive session");
                };
            });
    }
}
