using FluentValidation;
using WearDiary.Domain.Enums;

namespace WearDiary.Application.Features.Auth;

public sealed record ProviderAvailability(bool Google, bool Apple);

public sealed record RegisterRequest(
    string Email,
    string Password,
    string FirstName,
    string? LastName,
    string Username,
    bool AcceptedTermsOfService,
    bool AcceptedPrivacyNotice,
    bool MarketingConsent = false,
    string? PreferredLanguage = null,
    string? TimezoneId = null);

public sealed record RegisterResponse(
    Guid UserId,
    string Email,
    string Username,
    bool EmailVerificationRequired);

public sealed record LoginRequest(
    string EmailOrUsername,
    string Password,
    string? DeviceName = null);

public sealed record AuthSessionResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    AuthUserSummaryDto User);

public sealed record AuthUserSummaryDto(
    Guid Id,
    string Email,
    string Username,
    string DisplayName,
    bool EmailVerified,
    bool OnboardingCompleted,
    OnboardingStep OnboardingCurrentStep,
    string PreferredLanguage);

public sealed record RefreshTokenRequest(
    string RefreshToken,
    string? DeviceName = null);

public sealed record LogoutRequest(string? RefreshToken = null);

public sealed record VerifyEmailRequest(string Token);

public sealed record ResendVerificationRequest(string Email);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(
    string Token,
    string NewPassword);

public sealed record ExternalLoginRequest(
    string IdToken,
    string? RawNonce = null,
    string? FirstName = null,
    string? LastName = null,
    string? Username = null,
    bool AcceptedTermsOfService = false,
    bool AcceptedPrivacyNotice = false,
    bool MarketingConsent = false,
    string? PreferredLanguage = null,
    string? TimezoneId = null,
    string? DeviceName = null);

public sealed record GenericMessageResponse(string Message);

internal static class PasswordPolicy
{
    public static IRuleBuilderOptions<T, string> MustBeStrongPassword<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .MaximumLength(128).WithMessage("Password cannot exceed 128 characters.")
            .Must(p => p is not null && p.Any(char.IsUpper)).WithMessage("Password must contain at least one uppercase letter.")
            .Must(p => p is not null && p.Any(char.IsLower)).WithMessage("Password must contain at least one lowercase letter.")
            .Must(p => p is not null && p.Any(char.IsDigit)).WithMessage("Password must contain at least one digit.");
    }
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254);
        RuleFor(x => x.Password).MustBeStrongPassword();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.LastName).MaximumLength(80);
        RuleFor(x => x.Username).NotEmpty().MinimumLength(3).MaximumLength(30);
        RuleFor(x => x.AcceptedTermsOfService).Equal(true).WithMessage("Terms of Service must be accepted.");
        RuleFor(x => x.AcceptedPrivacyNotice).Equal(true).WithMessage("Privacy Notice must be acknowledged.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.EmailOrUsername).NotEmpty().MaximumLength(254);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
        RuleFor(x => x.DeviceName).MaximumLength(120);
    }
}

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
    }
}

public sealed class VerifyEmailRequestValidator : AbstractValidator<VerifyEmailRequest>
{
    public VerifyEmailRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(512);
    }
}

public sealed class ResendVerificationRequestValidator : AbstractValidator<ResendVerificationRequest>
{
    public ResendVerificationRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254);
    }
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254);
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(512);
        RuleFor(x => x.NewPassword).MustBeStrongPassword();
    }
}

public sealed class ExternalLoginRequestValidator : AbstractValidator<ExternalLoginRequest>
{
    public ExternalLoginRequestValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
        RuleFor(x => x.RawNonce).MaximumLength(512);
        RuleFor(x => x.DeviceName).MaximumLength(120);
    }
}
