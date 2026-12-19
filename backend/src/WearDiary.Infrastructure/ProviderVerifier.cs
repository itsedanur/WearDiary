using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using WearDiary.Application.Abstractions.Auth;
using WearDiary.Application.Common.Errors;
using WearDiary.Domain.Enums;

namespace WearDiary.Infrastructure;

internal sealed class ProviderVerifier(IConfiguration config) : IExternalAuthVerifier
{
    private const string Google = "https://accounts.google.com";
    private const string Apple = "https://appleid.apple.com";
    private static ConfigurationManager<OpenIdConnectConfiguration> Metadata(string issuer) =>
        new(issuer + "/.well-known/openid-configuration", new OpenIdConnectConfigurationRetriever());
    private readonly ConfigurationManager<OpenIdConnectConfiguration> google = Metadata(Google);
    private readonly ConfigurationManager<OpenIdConnectConfiguration> apple = Metadata(Apple);

    public Task<VerifiedExternalIdentity> VerifyGoogleAsync(string idToken, CancellationToken cancellationToken) =>
        Verify(ExternalAuthProvider.Google, idToken, null, cancellationToken);

    public Task<VerifiedExternalIdentity> VerifyAppleAsync(string identityToken, string? rawNonce, CancellationToken cancellationToken) =>
        Verify(ExternalAuthProvider.Apple, identityToken, rawNonce, cancellationToken);

    private string? ClientId(ExternalAuthProvider provider) =>
        (config[$"OAuth:{provider}:ClientId"] ?? config[$"OAuth:{provider}ClientIds:0"])?.Trim();

    public bool IsConfigured(ExternalAuthProvider provider)
    {
        var id = ClientId(provider);
        if (string.IsNullOrEmpty(id) || id.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
            || id.Contains("REPLACE", StringComparison.OrdinalIgnoreCase)) return false;
        return provider switch
        {
            ExternalAuthProvider.Google => id.EndsWith(".apps.googleusercontent.com", StringComparison.Ordinal),
            ExternalAuthProvider.Apple => id.Contains('.') && !id.Any(char.IsWhiteSpace),
            _ => false
        };
    }

    private async Task<VerifiedExternalIdentity> Verify(ExternalAuthProvider provider, string token, string? nonce, CancellationToken ct)
    {
        var client = ClientId(provider);
        if (!IsConfigured(provider))
            throw new ApplicationLayerException(AppErrorCode.ServiceUnavailable, "auth.provider_unavailable", "Provider unavailable.");
        var isApple = provider == ExternalAuthProvider.Apple;
        var manager = isApple ? apple : google;
        var metadata = await manager.GetConfigurationAsync(ct);
        var result = await new JsonWebTokenHandler { MapInboundClaims = false }.ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuers = isApple ? [Apple] : [Google, "accounts.google.com"],
            ValidAudience = client, ValidateIssuerSigningKey = true, IssuerSigningKeys = metadata.SigningKeys,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256], ClockSkew = TimeSpan.FromSeconds(15)
        });
        if (result.Exception is SecurityTokenSignatureKeyNotFoundException) manager.RequestRefresh();
        string? Claim(string name) => result.ClaimsIdentity.FindFirst(name)?.Value;
        if (!result.IsValid || Claim("sub") is not { Length: > 0 } subject ||
            (isApple && (nonce is not { Length: >= 16 } ||
                Claim("nonce") != Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(nonce))))))
            throw new ApplicationLayerException(AppErrorCode.Unauthorized, "auth.provider_invalid", "Invalid identity.");
        return new(provider, subject, Claim("email"), bool.TryParse(Claim("email_verified"), out var verified) && verified,
            isApple && bool.TryParse(Claim("is_private_email"), out var relay) && relay, Claim("given_name"), Claim("family_name"), ((JsonWebToken)result.SecurityToken).IssuedAt);
    }
}
