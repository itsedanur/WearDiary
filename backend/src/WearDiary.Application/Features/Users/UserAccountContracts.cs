using FluentValidation;
using WearDiary.Domain.Enums;

namespace WearDiary.Application.Features.Users;

public sealed record MyProfileResponse(
    Guid Id,
    string Email,
    bool EmailVerified,
    bool HasPassword,
    string Username,
    string FirstName,
    string? LastName,
    string DisplayName,
    string? Bio,
    string? City,
    string? AvatarUrl,
    string? AvatarThumbnailUrl,
    bool OnboardingCompleted,
    OnboardingStep OnboardingCurrentStep,
    IReadOnlyList<string> StylePreferences,
    IReadOnlyList<string> UsageGoals,
    UserSettingsDto Settings,
    UserPrivacySettingsDto Privacy,
    DateTimeOffset CreatedAtUtc);

public sealed record PublicUserProfileResponse(
    Guid Id,
    string Username,
    string DisplayName,
    string? Bio,
    string? City,
    string? AvatarUrl,
    string? AvatarThumbnailUrl,
    IReadOnlyList<string> StylePreferences,
    VisibilityLevel ProfileVisibility,
    DateTimeOffset CreatedAtUtc);

public sealed record UserSettingsDto(
    string PreferredLanguage,
    string TimezoneId);

public sealed record UserPrivacySettingsDto(
    VisibilityLevel ProfileVisibility,
    VisibilityLevel WardrobeVisibility,
    VisibilityLevel OutfitVisibility,
    VisibilityLevel StyleDiaryVisibility,
    VisibilityLevel FavoriteCollectionsVisibility,
    VisibilityLevel PurchasePriceVisibility,
    VisibilityLevel PersonalNotesVisibility,
    VisibilityLevel PeopleAndLocationsVisibility,
    int MediaAccessVersion);

public sealed record UpdateProfileRequest(
    string? FirstName,
    string? LastName,
    string? DisplayName,
    string? Username,
    string? Bio,
    string? City);

public sealed record UpdateSettingsRequest(
    string? PreferredLanguage,
    string? TimezoneId);

public sealed record UpdatePrivacySettingsRequest(
    VisibilityLevel? ProfileVisibility,
    VisibilityLevel? WardrobeVisibility,
    VisibilityLevel? OutfitVisibility,
    VisibilityLevel? StyleDiaryVisibility,
    VisibilityLevel? FavoriteCollectionsVisibility,
    VisibilityLevel? PurchasePriceVisibility,
    VisibilityLevel? PersonalNotesVisibility,
    VisibilityLevel? PeopleAndLocationsVisibility);

public sealed record UsernameAvailabilityResponse(
    string Username,
    bool Available,
    string? Reason);

public sealed record AvatarUploadResponse(
    string AvatarUrl,
    string AvatarThumbnailUrl,
    int MediaAccessVersion);

public sealed record BlockedUserDto(
    Guid UserId,
    string Username,
    string DisplayName,
    DateTimeOffset BlockedAtUtc);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);

public sealed record DeleteAccountRequest(
    string ConfirmationText,
    string? CurrentPassword = null,
    ExternalAuthProvider? Provider = null,
    string? IdToken = null,
    string? RawNonce = null);

public sealed record DeleteAccountResponse(
    Guid DeletionRequestId,
    string Status,
    DateTimeOffset CompletedAtUtc);

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FirstName).MaximumLength(80);
        RuleFor(x => x.LastName).MaximumLength(80);
        RuleFor(x => x.DisplayName).MaximumLength(120);
        RuleFor(x => x.Username).MinimumLength(3).MaximumLength(30).When(x => x.Username is not null);
        RuleFor(x => x.Bio).MaximumLength(500);
        RuleFor(x => x.City).MaximumLength(100);
    }
}

public sealed class UpdateSettingsRequestValidator : AbstractValidator<UpdateSettingsRequest>
{
    public UpdateSettingsRequestValidator()
    {
        RuleFor(x => x.PreferredLanguage)
            .Must(l => l is null || l.Equals("en", StringComparison.OrdinalIgnoreCase) || l.Equals("tr", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Language must be 'en' or 'tr'.");
        RuleFor(x => x.TimezoneId).MaximumLength(64);
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(128);
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Must(p => p is not null && p.Any(char.IsUpper))
            .Must(p => p is not null && p.Any(char.IsLower))
            .Must(p => p is not null && p.Any(char.IsDigit));
    }
}

public sealed class DeleteAccountRequestValidator : AbstractValidator<DeleteAccountRequest>
{
    public DeleteAccountRequestValidator()
    {
        RuleFor(x => x.ConfirmationText)
            .NotEmpty()
            .Must(t => string.Equals(t?.Trim(), "DELETE", StringComparison.Ordinal))
            .WithMessage("ConfirmationText must be 'DELETE'.");
        RuleFor(x => x.CurrentPassword).MaximumLength(128);
        RuleFor(x => x.Provider).IsInEnum();
        RuleFor(x => x.IdToken).MaximumLength(8192);
        RuleFor(x => x.RawNonce).MaximumLength(256);
    }
}
