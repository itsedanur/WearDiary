using FluentValidation;
using WearDiary.Application.Abstractions.Auth;
using WearDiary.Application.Abstractions.Clock;
using WearDiary.Application.Abstractions.Email;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Application.Abstractions.Security;
using WearDiary.Application.Common.Errors;
using WearDiary.Application.Common.Validation;
using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;
using WearDiary.Domain.ValueObjects;

namespace WearDiary.Application.Features.Auth;

public sealed class AuthService(
    IAuthStore authStore,
    IPasswordHashingService passwordHasher,
    ITokenService tokenService,
    IExternalAuthVerifier externalAuthVerifier,
    IEmailSender emailSender,
    IDateTimeProvider clock,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<RefreshTokenRequest> refreshValidator,
    IValidator<VerifyEmailRequest> verifyEmailValidator,
    IValidator<ResendVerificationRequest> resendValidator,
    IValidator<ForgotPasswordRequest> forgotPasswordValidator,
    IValidator<ResetPasswordRequest> resetPasswordValidator,
    IValidator<ExternalLoginRequest> externalLoginValidator)
{
    private const string CurrentTermsVersion = "2026-12-draft-v1";
    private static readonly TimeSpan EmailVerificationTtl = TimeSpan.FromHours(24);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan PasswordResetTtl = TimeSpan.FromHours(1);

    public ProviderAvailability Providers() => new(
        externalAuthVerifier.IsConfigured(ExternalAuthProvider.Google),
        externalAuthVerifier.IsConfigured(ExternalAuthProvider.Apple));

    public async Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        await registerValidator.ValidateAndThrowAppAsync(request, cancellationToken);

        var email = EmailAddress.Create(request.Email);
        var username = Username.Create(request.Username);

        if (await authStore.UsernameExistsAsync(username.Normalized, cancellationToken))
        {
            throw new ApplicationLayerException(AppErrorCode.Conflict, "auth.username_taken", "This username is already taken.");
        }

        if (await authStore.EmailExistsAsync(email.Normalized, cancellationToken))
        {
            passwordHasher.PerformDummyVerification(request.Password);
            return;
        }

        var utcNow = clock.UtcNow;
        var placeholderHash = "pending";
        var user = User.CreateWithPassword(
            email,
            username,
            placeholderHash,
            request.FirstName,
            request.LastName,
            request.PreferredLanguage ?? "en",
            request.TimezoneId ?? "UTC",
            utcNow);

        var computedHash = passwordHasher.HashPassword(user, request.Password);
        user.SetInitialPasswordHash(computedHash);

        user.AddConsentForCreation(UserConsent.Record(user.Id, ConsentType.TermsOfService, request.AcceptedTermsOfService, CurrentTermsVersion, utcNow));
        user.AddConsentForCreation(UserConsent.Record(user.Id, ConsentType.PrivacyNotice, request.AcceptedPrivacyNotice, CurrentTermsVersion, utcNow));
        user.AddConsentForCreation(UserConsent.Record(user.Id, ConsentType.Marketing, request.MarketingConsent, CurrentTermsVersion, utcNow));

        await authStore.AddUserAsync(user, cancellationToken);

        var rawVerificationToken = tokenService.GenerateOpaqueToken();
        var verificationToken = EmailVerificationToken.Create(
            user.Id,
            tokenService.HashToken(rawVerificationToken),
            email.Normalized,
            utcNow,
            utcNow.Add(EmailVerificationTtl));

        await authStore.AddEmailVerificationTokenAsync(verificationToken, cancellationToken);
        try { await authStore.SaveChangesAsync(cancellationToken); }
        catch (ApplicationLayerException ex) when (ex.MachineCode == "auth.email_taken") { return; }

        await emailSender.SendEmailVerificationAsync(
            user.Email,
            user.Profile.DisplayName,
            rawVerificationToken,
            user.Settings.PreferredLanguage,
            cancellationToken);

        
    }

    public async Task<AuthSessionResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAppAsync(request, cancellationToken);

        var identifier = request.EmailOrUsername.Trim().ToLowerInvariant();
        var user = identifier.Contains('@', StringComparison.Ordinal)
            ? await authStore.FindUserByEmailAsync(identifier, cancellationToken)
            : await authStore.FindUserByUsernameAsync(identifier, cancellationToken);

        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            passwordHasher.PerformDummyVerification(request.Password);
            throw new ApplicationLayerException(AppErrorCode.Unauthorized, "auth.invalid_credentials", "Invalid credentials.");
        }

        if (!passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            throw new ApplicationLayerException(AppErrorCode.Unauthorized, "auth.invalid_credentials", "Invalid credentials.");
        }

        EnsureAccountStatusAllowed(user);

        if (!user.EmailVerified)
        {
            throw new ApplicationLayerException(
                AppErrorCode.Forbidden,
                "auth.email_not_verified",
                "Please verify your email address before signing in.");
        }

        return await IssueNewSessionAsync(user, request.DeviceName, familyId: null, cancellationToken);
    }

    public async Task<AuthSessionResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        await refreshValidator.ValidateAndThrowAppAsync(request, cancellationToken);

        var utcNow = clock.UtcNow;
        var tokenHash = tokenService.HashToken(request.RefreshToken);
        var existing = await authStore.FindRefreshTokenByHashAsync(tokenHash, cancellationToken);

        if (existing is null)
        {
            throw new ApplicationLayerException(AppErrorCode.Unauthorized, "auth.refresh_token_invalid", "Refresh token is invalid.");
        }

        if (existing.IsRevoked)
        {
            // Reuse detection: revoke entire token family immediately
            var family = await authStore.GetRefreshTokensByFamilyAsync(existing.FamilyId, cancellationToken);
            foreach (var token in family)
            {
                token.Revoke("TokenReuseDetected", utcNow);
            }
            await authStore.SaveChangesAsync(cancellationToken);

            throw new ApplicationLayerException(
                AppErrorCode.Unauthorized,
                "auth.refresh_token_reused",
                "Refresh token reuse detected. All sessions in this family have been revoked.");
        }

        if (existing.IsExpired(utcNow))
        {
            existing.Revoke("Expired", utcNow);
            await authStore.SaveChangesAsync(cancellationToken);
            throw new ApplicationLayerException(AppErrorCode.Unauthorized, "auth.refresh_token_expired", "Refresh token has expired.");
        }

        var user = await authStore.FindUserByIdAsync(existing.UserId, cancellationToken)
            ?? throw new ApplicationLayerException(AppErrorCode.Unauthorized, "auth.refresh_token_invalid", "User not found.");

        EnsureAccountStatusAllowed(user);
        if (!user.EmailVerified)
        {
            throw new ApplicationLayerException(AppErrorCode.Forbidden, "auth.email_not_verified", "Email is not verified.");
        }

        var newRawRefreshToken = tokenService.GenerateOpaqueToken();
        var replacement = RefreshToken.Issue(
            user.Id,
            tokenService.HashToken(newRawRefreshToken),
            existing.FamilyId,
            request.DeviceName ?? existing.DeviceName,
            utcNow,
            utcNow.Add(tokenService.RefreshTokenLifetime));

        existing.Rotate(replacement.Id, utcNow);
        await authStore.AddRefreshTokenAsync(replacement, cancellationToken);
        await authStore.SaveChangesAsync(cancellationToken);

        var accessToken = tokenService.CreateAccessToken(user, replacement.FamilyId);
        return BuildSessionResponse(user, accessToken, newRawRefreshToken);
    }

    public async Task LogoutAsync(Guid currentUserId, LogoutRequest request, CancellationToken cancellationToken)
    {
        var utcNow = clock.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var tokenHash = tokenService.HashToken(request.RefreshToken);
            var existing = await authStore.FindRefreshTokenByHashAsync(tokenHash, cancellationToken);
            if (existing is not null && existing.UserId == currentUserId)
            {
                var family = await authStore.GetRefreshTokensByFamilyAsync(existing.FamilyId, cancellationToken);
                foreach (var token in family)
                {
                    token.Revoke("UserLogout", utcNow);
                }
                await authStore.SaveChangesAsync(cancellationToken);
                return;
            }
        }

        throw new ApplicationLayerException(AppErrorCode.ValidationFailed, "auth.invalid_session", "Session required.");
    }

    public async Task LogoutAllAsync(Guid currentUserId, CancellationToken cancellationToken)
    {
        var utcNow = clock.UtcNow;
        var user = await authStore.FindUserByIdAsync(currentUserId, cancellationToken)
            ?? throw new ApplicationLayerException(AppErrorCode.NotFound, "user.not_found", "User not found.");

        user.IncrementTokenVersion(utcNow);
        await authStore.RevokeAllActiveRefreshTokensAsync(currentUserId, "LogoutAllDevices", utcNow, cancellationToken);
        await authStore.SaveChangesAsync(cancellationToken);
    }

    public async Task<GenericMessageResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        await verifyEmailValidator.ValidateAndThrowAppAsync(request, cancellationToken);

        var utcNow = clock.UtcNow;
        var hash = tokenService.HashToken(request.Token.Trim());
        var token = await authStore.FindEmailVerificationTokenByHashAsync(hash, cancellationToken);

        if (token is null || !token.IsUsable(utcNow))
        {
            throw new ApplicationLayerException(
                AppErrorCode.ValidationFailed,
                "auth.verification_token_invalid",
                "Verification token is invalid or has expired.");
        }

        var user = await authStore.FindUserByIdAsync(token.UserId, cancellationToken)
            ?? throw new ApplicationLayerException(AppErrorCode.ValidationFailed, "auth.verification_token_invalid", "Verification token is invalid.");

        EnsureAccountStatusAllowed(user);
        token.MarkUsed(utcNow);
        if (user.EmailNormalized != token.EmailNormalized)
            throw new ApplicationLayerException(AppErrorCode.ValidationFailed, "auth.verification_token_invalid", "Invalid code.");
        user.MarkEmailVerified(utcNow);
        await authStore.SaveChangesAsync(cancellationToken);

        return new GenericMessageResponse("Email verified successfully.");
    }

    public async Task<GenericMessageResponse> ResendVerificationAsync(ResendVerificationRequest request, CancellationToken cancellationToken)
    {
        await resendValidator.ValidateAndThrowAppAsync(request, cancellationToken);

        const string genericMessage = "If an unverified account exists for this email address, a verification email has been sent.";
        var normalizedEmail = EmailAddress.Create(request.Email).Normalized;
        var user = await authStore.FindUserByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || user.EmailVerified || user.Status != AccountStatus.Active)
        {
            return new GenericMessageResponse(genericMessage);
        }

        var utcNow = clock.UtcNow;
        var latest = await authStore.GetLatestEmailVerificationTokenAsync(user.Id, cancellationToken);
        if (latest is not null && utcNow - latest.CreatedAtUtc < ResendCooldown)
        {
            return new GenericMessageResponse(genericMessage);
        }

        await authStore.InvalidateActiveEmailVerificationTokensAsync(user.Id, utcNow, cancellationToken);

        var rawToken = tokenService.GenerateOpaqueToken();
        var nextToken = EmailVerificationToken.Create(
            user.Id,
            tokenService.HashToken(rawToken),
            user.EmailNormalized,
            utcNow,
            utcNow.Add(EmailVerificationTtl));

        await authStore.AddEmailVerificationTokenAsync(nextToken, cancellationToken);
        await authStore.SaveChangesAsync(cancellationToken);

        await emailSender.SendEmailVerificationAsync(
            user.Email,
            user.Profile.DisplayName,
            rawToken,
            user.Settings.PreferredLanguage,
            cancellationToken);

        return new GenericMessageResponse(genericMessage);
    }

    public async Task<GenericMessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await forgotPasswordValidator.ValidateAndThrowAppAsync(request, cancellationToken);

        const string genericMessage = "If an active account exists for this email address, password reset instructions have been sent.";
        var normalizedEmail = EmailAddress.Create(request.Email).Normalized;
        var user = await authStore.FindUserByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || user.Status != AccountStatus.Active || user.PasswordHash is null)
        {
            return new GenericMessageResponse(genericMessage);
        }

        var utcNow = clock.UtcNow;
        await authStore.InvalidateActivePasswordResetTokensAsync(user.Id, utcNow, cancellationToken);

        var rawToken = tokenService.GenerateOpaqueToken();
        var resetToken = PasswordResetToken.Create(
            user.Id,
            tokenService.HashToken(rawToken),
            utcNow,
            utcNow.Add(PasswordResetTtl));

        await authStore.AddPasswordResetTokenAsync(resetToken, cancellationToken);
        await authStore.SaveChangesAsync(cancellationToken);

        await emailSender.SendPasswordResetAsync(
            user.Email,
            user.Profile.DisplayName,
            rawToken,
            user.Settings.PreferredLanguage,
            cancellationToken);

        return new GenericMessageResponse(genericMessage);
    }

    public async Task<GenericMessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await resetPasswordValidator.ValidateAndThrowAppAsync(request, cancellationToken);

        var utcNow = clock.UtcNow;
        var hash = tokenService.HashToken(request.Token.Trim());
        var token = await authStore.FindPasswordResetTokenByHashAsync(hash, cancellationToken);

        if (token is null || !token.IsUsable(utcNow))
        {
            throw new ApplicationLayerException(
                AppErrorCode.ValidationFailed,
                "auth.reset_token_invalid",
                "Password reset token is invalid or has expired.");
        }

        var user = await authStore.FindUserByIdAsync(token.UserId, cancellationToken)
            ?? throw new ApplicationLayerException(AppErrorCode.ValidationFailed, "auth.reset_token_invalid", "Password reset token is invalid.");

        EnsureAccountStatusAllowed(user);

        var newHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.ChangePasswordHash(newHash, utcNow);
        token.MarkUsed(utcNow);

        await authStore.RevokeAllActiveRefreshTokensAsync(user.Id, "PasswordReset", utcNow, cancellationToken);
        await authStore.SaveChangesAsync(cancellationToken);

        await emailSender.SendPasswordChangedNoticeAsync(
            user.Email,
            user.Profile.DisplayName,
            user.Settings.PreferredLanguage,
            cancellationToken);

        return new GenericMessageResponse("Password has been reset successfully.");
    }

    public Task<AuthSessionResponse> SignInWithGoogleAsync(ExternalLoginRequest request, CancellationToken cancellationToken) =>
        SignInExternalAsync(ExternalAuthProvider.Google, request, cancellationToken);

    public Task<AuthSessionResponse> SignInWithAppleAsync(ExternalLoginRequest request, CancellationToken cancellationToken) =>
        SignInExternalAsync(ExternalAuthProvider.Apple, request, cancellationToken);

    private async Task<AuthSessionResponse> SignInExternalAsync(
        ExternalAuthProvider provider,
        ExternalLoginRequest request,
        CancellationToken cancellationToken)
    {
        await externalLoginValidator.ValidateAndThrowAppAsync(request, cancellationToken);

        var verified = provider == ExternalAuthProvider.Google
            ? await externalAuthVerifier.VerifyGoogleAsync(request.IdToken, cancellationToken)
            : await externalAuthVerifier.VerifyAppleAsync(request.IdToken, request.RawNonce, cancellationToken);

        var existingUser = await authStore.FindUserByExternalLoginAsync(provider, verified.Subject, cancellationToken);
        if (existingUser is not null)
        {
            EnsureAccountStatusAllowed(existingUser);
            return await IssueNewSessionAsync(existingUser, request.DeviceName, familyId: null, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(verified.Email) || !verified.EmailVerified)
        {
            throw new ApplicationLayerException(
                AppErrorCode.Unauthorized,
                "auth.external_email_unverified",
                "External identity provider did not supply a verified email address.");
        }

        var normalizedEmail = EmailAddress.Create(verified.Email);

        // Security rule: never silently auto-link an external login to an existing password account by email alone.
        var matchingEmailUser = await authStore.FindUserByEmailAsync(normalizedEmail.Normalized, cancellationToken);
        if (matchingEmailUser is not null)
        {
            throw new ApplicationLayerException(
                AppErrorCode.Conflict,
                "auth.external_link_confirmation_required",
                "An account with this email already exists. Please sign in with your existing method first.");
        }

        if (!request.AcceptedTermsOfService || !request.AcceptedPrivacyNotice)
        {
            throw new ApplicationLayerException(
                AppErrorCode.ValidationFailed,
                "auth.consent_required",
                "Terms of Service and Privacy Notice must be accepted to create an account.");
        }

        var utcNow = clock.UtcNow;
        var username = await ResolveUniqueExternalUsernameAsync(request.Username, normalizedEmail.Value, cancellationToken);
        var firstName = string.IsNullOrWhiteSpace(request.FirstName)
            ? (string.IsNullOrWhiteSpace(verified.FirstName) ? username.Value : verified.FirstName)
            : request.FirstName;
        var lastName = request.LastName ?? verified.LastName;

        var newUser = User.CreateExternal(
            normalizedEmail,
            username,
            emailVerified: true,
            firstName,
            lastName,
            request.PreferredLanguage ?? "en",
            request.TimezoneId ?? "UTC",
            utcNow);

        newUser.AddExternalLoginForCreation(
            ExternalLogin.Create(
                newUser.Id,
                provider,
                verified.Subject,
                normalizedEmail.Normalized,
                verified.IsPrivateRelayEmail,
                utcNow));

        newUser.AddConsentForCreation(UserConsent.Record(newUser.Id, ConsentType.TermsOfService, true, CurrentTermsVersion, utcNow));
        newUser.AddConsentForCreation(UserConsent.Record(newUser.Id, ConsentType.PrivacyNotice, true, CurrentTermsVersion, utcNow));
        newUser.AddConsentForCreation(UserConsent.Record(newUser.Id, ConsentType.Marketing, request.MarketingConsent, CurrentTermsVersion, utcNow));

        await authStore.AddUserAsync(newUser, cancellationToken);
        await authStore.SaveChangesAsync(cancellationToken);

        return await IssueNewSessionAsync(newUser, request.DeviceName, familyId: null, cancellationToken);
    }

    private async Task<Username> ResolveUniqueExternalUsernameAsync(
        string? requestedUsername,
        string email,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(requestedUsername))
        {
            var requested = Username.Create(requestedUsername);
            if (await authStore.UsernameExistsAsync(requested.Normalized, cancellationToken))
            {
                throw new ApplicationLayerException(AppErrorCode.Conflict, "auth.username_taken", "This username is already taken.");
            }
            return requested;
        }

        var prefix = new string(email.Split('@')[0].Where(char.IsLetterOrDigit).Take(16).ToArray()).ToLowerInvariant();
        if (prefix.Length < 3 || Username.IsReserved(prefix))
        {
            prefix = "member";
        }

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var suffix = Guid.NewGuid().ToString("N")[..6];
            var candidate = Username.Create($"{prefix}_{suffix}");
            if (!await authStore.UsernameExistsAsync(candidate.Normalized, cancellationToken))
            {
                return candidate;
            }
        }

        return Username.Create($"member_{Guid.NewGuid().ToString("N")[..10]}");
    }

    private async Task<AuthSessionResponse> IssueNewSessionAsync(
        User user,
        string? deviceName,
        Guid? familyId,
        CancellationToken cancellationToken)
    {
        var utcNow = clock.UtcNow;
        var rawRefreshToken = tokenService.GenerateOpaqueToken();
        var refreshToken = RefreshToken.Issue(
            user.Id,
            tokenService.HashToken(rawRefreshToken),
            familyId ?? Guid.NewGuid(),
            deviceName,
            utcNow,
            utcNow.Add(tokenService.RefreshTokenLifetime));

        await authStore.AddRefreshTokenAsync(refreshToken, cancellationToken);
        await authStore.SaveChangesAsync(cancellationToken);

        var accessToken = tokenService.CreateAccessToken(user, refreshToken.FamilyId);
        return BuildSessionResponse(user, accessToken, rawRefreshToken);
    }

    private AuthSessionResponse BuildSessionResponse(User user, string accessToken, string rawRefreshToken) =>
        new(
            accessToken,
            rawRefreshToken,
            (int)tokenService.AccessTokenLifetime.TotalSeconds,
            new AuthUserSummaryDto(
                user.Id,
                user.Email,
                user.Username,
                user.Profile.DisplayName,
                user.EmailVerified,
                user.Profile.OnboardingCompleted,
                user.Profile.OnboardingCurrentStep,
                user.Settings.PreferredLanguage));

    private static void EnsureAccountStatusAllowed(User user)
    {
        if (user.Status == AccountStatus.Disabled)
        {
            throw new ApplicationLayerException(AppErrorCode.Forbidden, "auth.account_disabled", "This account has been disabled.");
        }

        if (user.Status is AccountStatus.PendingDeletion or AccountStatus.Deleted)
        {
            throw new ApplicationLayerException(AppErrorCode.Forbidden, "auth.account_deleted", "This account is no longer active.");
        }
    }
}
