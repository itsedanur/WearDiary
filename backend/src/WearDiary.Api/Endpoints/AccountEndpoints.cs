using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Microsoft.AspNetCore.Mvc;
using WearDiary.Application.Features.Auth;
using WearDiary.Application.Features.Users;
using WearDiary.Application.Features.Onboarding;

namespace WearDiary.Api.Endpoints;

public static class AccountEndpoints
{
    private static Guid Id(ClaimsPrincipal user) => Guid.Parse(user.FindFirst("sub")!.Value);

    public static void MapAccounts(this WebApplication app, ApiVersionSet versions)
    {
        var api = app.MapGroup("/api/v{version:apiVersion}").WithApiVersionSet(versions)
            .MapToApiVersion(new ApiVersion(1, 0));
        var auth = api.MapGroup("/auth").WithTags("Authentication").RequireRateLimiting("Account");
        auth.MapGet("/providers", (AuthService service) => service.Providers());
        auth.MapPost("/login", (AuthService service, LoginRequest body, CancellationToken ct) =>
            service.LoginAsync(body, ct));
        auth.MapPost("/refresh", (AuthService service, RefreshTokenRequest body, CancellationToken ct) =>
            service.RefreshAsync(body, ct));
        auth.MapPost("/verify-email", (AuthService service, VerifyEmailRequest body, CancellationToken ct) =>
            service.VerifyEmailAsync(body, ct));
        auth.MapPost("/resend-verification", (AuthService service, ResendVerificationRequest body, CancellationToken ct) =>
            service.ResendVerificationAsync(body, ct));
        auth.MapPost("/forgot-password", (AuthService service, ForgotPasswordRequest body, CancellationToken ct) =>
            service.ForgotPasswordAsync(body, ct));
        auth.MapPost("/reset-password", (AuthService service, ResetPasswordRequest body, CancellationToken ct) =>
            service.ResetPasswordAsync(body, ct));
        auth.MapPost("/google", (AuthService service, ExternalLoginRequest body, CancellationToken ct) =>
            service.SignInWithGoogleAsync(body, ct));
        auth.MapPost("/apple", (AuthService service, ExternalLoginRequest body, CancellationToken ct) =>
            service.SignInWithAppleAsync(body, ct));

        auth.MapPost("/register", async (AuthService service, RegisterRequest body, CancellationToken ct) =>
        {
            await service.RegisterAsync(body, ct);
            return Results.Accepted();
        });
        auth.MapPost("/logout", (AuthService service, ClaimsPrincipal user, LogoutRequest body, CancellationToken ct) =>
            service.LogoutAsync(Id(user), body, ct)).RequireAuthorization();
        auth.MapPost("/logout-all", (AuthService service, ClaimsPrincipal user, CancellationToken ct) =>
            service.LogoutAllAsync(Id(user), ct)).RequireAuthorization();

        api.MapGet("/account/export", (UserAccountService service, ClaimsPrincipal user, HttpResponse response, CancellationToken ct) =>
        {
            response.Headers.CacheControl = "private, no-store";
            response.Headers.ContentDisposition = "attachment; filename=weardiary.json";
            return service.ExportAsync(Id(user), ct);
        }).WithTags("Account").RequireAuthorization().RequireRateLimiting("Account");

        var users = api.MapGroup("/users").WithTags("Users").RequireAuthorization().RequireRateLimiting("Member");
        users.MapGet("/username-availability", (UserAccountService service, ClaimsPrincipal user, string username, CancellationToken ct) =>
            service.CheckUsernameAvailabilityAsync(username, Id(user), ct));
        users.MapGet("/{username}", (UserAccountService service, ClaimsPrincipal user, string username, CancellationToken ct) =>
            service.GetProfileByUsernameAsync(Id(user), username, ct));
        users.MapGet("/{id:guid}/avatar/media", async (UserAccountService service, ClaimsPrincipal user, Guid id, string? kind, int? v, HttpResponse response, CancellationToken ct) =>
        {
            var media = await service.OpenAuthorizedAvatarMediaAsync(Id(user), id, kind == "thumbnail", v, ct);
            response.Headers.CacheControl = "private, no-store";
            return Results.Stream(media.Content, media.ContentType);
        });
        users.MapPost("/me/avatar", (UserAccountService service, ClaimsPrincipal user, HttpRequest request, CancellationToken ct) =>
            service.UploadAvatarAsync(Id(user), request.Body, request.ContentType ?? "", request.ContentLength ?? 0, ct))
            .Accepts<byte[]>("image/jpeg", "image/png");
        users.MapPost("/{id:guid}/block", (UserAccountService service, ClaimsPrincipal user, Guid id, CancellationToken ct) =>
            service.BlockUserAsync(Id(user), id, ct));
        users.MapDelete("/{id:guid}/block", (UserAccountService service, ClaimsPrincipal user, Guid id, CancellationToken ct) =>
            service.UnblockUserAsync(Id(user), id, ct));
        users.MapGet("/me", (UserAccountService service, ClaimsPrincipal user, CancellationToken ct) =>
            service.GetMeAsync(Id(user), ct));
        users.MapPatch("/me", (UserAccountService service, ClaimsPrincipal user, [FromBody] UpdateProfileRequest body, CancellationToken ct) =>
            service.UpdateMeAsync(Id(user), body, ct));
        users.MapDelete("/me/avatar", (UserAccountService service, ClaimsPrincipal user, CancellationToken ct) =>
            service.DeleteAvatarAsync(Id(user), ct));
        users.MapGet("/me/onboarding", (OnboardingService service, ClaimsPrincipal user, CancellationToken ct) =>
            service.GetOnboardingAsync(Id(user), ct));
        users.MapPatch("/me/onboarding", (OnboardingService service, ClaimsPrincipal user, [FromBody] PatchOnboardingRequest body, CancellationToken ct) =>
            service.PatchOnboardingAsync(Id(user), body, ct));
        users.MapPost("/me/onboarding/complete", (OnboardingService service, ClaimsPrincipal user, CancellationToken ct) =>
            service.CompleteOnboardingAsync(Id(user), ct));
        users.MapGet("/me/settings", (UserAccountService service, ClaimsPrincipal user, CancellationToken ct) =>
            service.GetSettingsAsync(Id(user), ct));
        users.MapPatch("/me/settings", (UserAccountService service, ClaimsPrincipal user, [FromBody] UpdateSettingsRequest body, CancellationToken ct) =>
            service.UpdateSettingsAsync(Id(user), body, ct));
        users.MapGet("/me/privacy", (UserAccountService service, ClaimsPrincipal user, CancellationToken ct) =>
            service.GetPrivacyAsync(Id(user), ct));
        users.MapPatch("/me/privacy", (UserAccountService service, ClaimsPrincipal user, [FromBody] UpdatePrivacySettingsRequest body, CancellationToken ct) =>
            service.UpdatePrivacyAsync(Id(user), body, ct));
        users.MapGet("/me/blocked-users", (UserAccountService service, ClaimsPrincipal user, CancellationToken ct) =>
            service.ListBlockedUsersAsync(Id(user), ct));
        users.MapPost("/me/change-password", (UserAccountService service, ClaimsPrincipal user, [FromBody] ChangePasswordRequest body, CancellationToken ct) =>
            service.ChangePasswordAsync(Id(user), body, ct)).RequireRateLimiting("Account");
        users.MapDelete("/me", (UserAccountService service, ClaimsPrincipal user, [FromBody] DeleteAccountRequest body, CancellationToken ct) =>
            service.DeleteAccountAsync(Id(user), body, ct)).RequireRateLimiting("Account");
    }
}
