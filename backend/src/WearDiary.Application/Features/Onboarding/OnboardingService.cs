using FluentValidation;
using WearDiary.Application.Abstractions.Clock;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Application.Common.Errors;
using WearDiary.Application.Common.Validation;
using WearDiary.Application.Features.Users;
using WearDiary.Domain.Enums;
using WearDiary.Domain.ValueObjects;

namespace WearDiary.Application.Features.Onboarding;

public sealed record OnboardingStateResponse(
    OnboardingStep CurrentStep,
    bool Completed,
    DateTimeOffset? CompletedAtUtc,
    string DisplayName,
    string Username,
    string? Bio,
    IReadOnlyList<string> StylePreferences,
    IReadOnlyList<string> UsageGoals,
    UserPrivacySettingsDto Privacy);

public sealed record PatchOnboardingRequest(
    OnboardingStep? CurrentStep,
    string? DisplayName,
    string? Username,
    string? Bio,
    IReadOnlyList<string>? StylePreferences,
    IReadOnlyList<string>? UsageGoals,
    UpdatePrivacySettingsRequest? Privacy);

public sealed class PatchOnboardingRequestValidator : AbstractValidator<PatchOnboardingRequest>
{
    public PatchOnboardingRequestValidator()
    {
        RuleFor(x => x.CurrentStep).IsInEnum();
        RuleFor(x => x.DisplayName).MaximumLength(120);
        RuleFor(x => x.Username).MinimumLength(3).MaximumLength(30).When(x => x.Username is not null);
        RuleFor(x => x.Bio).MaximumLength(500);
        RuleForEach(x => x.StylePreferences)
            .Must(s => OnboardingCatalog.StyleOptions.Contains(s))
            .WithMessage("Unsupported style preference option.")
            .When(x => x.StylePreferences is not null);
        RuleForEach(x => x.UsageGoals)
            .Must(g => OnboardingCatalog.UsageGoals.Contains(g))
            .WithMessage("Unsupported usage goal option.")
            .When(x => x.UsageGoals is not null);
    }
}

public sealed class OnboardingService(
    IUserStore userStore,
    IDateTimeProvider clock,
    IValidator<PatchOnboardingRequest> validator)
{
    public async Task<OnboardingStateResponse> GetOnboardingAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userStore.GetUserWithDetailsByIdAsync(userId, cancellationToken)
            ?? throw new ApplicationLayerException(AppErrorCode.NotFound, "user.not_found", "User not found.");

        var prefs = await userStore.GetPreferencesAsync(userId, cancellationToken);
        return MapState(user, prefs);
    }

    public async Task<OnboardingStateResponse> PatchOnboardingAsync(
        Guid userId,
        PatchOnboardingRequest request,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAppAsync(request, cancellationToken);
        var user = await userStore.GetUserWithDetailsByIdAsync(userId, cancellationToken)
            ?? throw new ApplicationLayerException(AppErrorCode.NotFound, "user.not_found", "User not found.");

        user.EnsureCanAuthenticate();
        var utcNow = clock.UtcNow;

        if (request.Username is not null)
        {
            var newUsername = Username.Create(request.Username);
            if (await userStore.IsUsernameTakenByOtherAsync(newUsername.Normalized, userId, cancellationToken))
            {
                throw new ApplicationLayerException(AppErrorCode.Conflict, "auth.username_taken", "This username is already taken.");
            }
            user.UpdateUsername(newUsername, utcNow);
        }

        if (request.DisplayName is not null || request.Bio is not null)
        {
            user.Profile.UpdateProfile(request.DisplayName, null, null, request.Bio, null, utcNow);
        }

        if (request.StylePreferences is not null)
        {
            await userStore.ReplacePreferencesAsync(
                userId,
                StylePreferenceCategory.Style,
                request.StylePreferences.Distinct(StringComparer.Ordinal).ToArray(),
                utcNow,
                cancellationToken);
        }

        if (request.UsageGoals is not null)
        {
            await userStore.ReplacePreferencesAsync(
                userId,
                StylePreferenceCategory.UsageGoal,
                request.UsageGoals.Distinct(StringComparer.Ordinal).ToArray(),
                utcNow,
                cancellationToken);
        }

        if (request.Privacy is not null)
        {
            user.PrivacySettings.Update(
                request.Privacy.ProfileVisibility,
                request.Privacy.WardrobeVisibility,
                request.Privacy.OutfitVisibility,
                request.Privacy.StyleDiaryVisibility,
                request.Privacy.FavoriteCollectionsVisibility,
                request.Privacy.PurchasePriceVisibility,
                request.Privacy.PersonalNotesVisibility,
                request.Privacy.PeopleAndLocationsVisibility,
                utcNow);
        }

        if (request.CurrentStep.HasValue)
        {
            user.Profile.AdvanceOnboardingStep(request.CurrentStep.Value, utcNow);
        }

        await userStore.SaveChangesAsync(cancellationToken);
        var prefs = await userStore.GetPreferencesAsync(userId, cancellationToken);
        return MapState(user, prefs);
    }

    public async Task<OnboardingStateResponse> CompleteOnboardingAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userStore.GetUserWithDetailsByIdAsync(userId, cancellationToken)
            ?? throw new ApplicationLayerException(AppErrorCode.NotFound, "user.not_found", "User not found.");

        user.EnsureCanAuthenticate();
        user.Profile.CompleteOnboarding(clock.UtcNow);
        await userStore.SaveChangesAsync(cancellationToken);

        var prefs = await userStore.GetPreferencesAsync(userId, cancellationToken);
        return MapState(user, prefs);
    }

    private static OnboardingStateResponse MapState(
        WearDiary.Domain.Entities.User user,
        IReadOnlyList<WearDiary.Domain.Entities.UserStylePreference> prefs) =>
        new(
            user.Profile.OnboardingCurrentStep,
            user.Profile.OnboardingCompleted,
            user.Profile.OnboardingCompletedAtUtc,
            user.Profile.DisplayName,
            user.Username,
            user.Profile.Bio,
            prefs.Where(p => p.Category == StylePreferenceCategory.Style).Select(p => p.Value).ToArray(),
            prefs.Where(p => p.Category == StylePreferenceCategory.UsageGoal).Select(p => p.Value).ToArray(),
            new UserPrivacySettingsDto(
                user.PrivacySettings.ProfileVisibility,
                user.PrivacySettings.WardrobeVisibility,
                user.PrivacySettings.OutfitVisibility,
                user.PrivacySettings.StyleDiaryVisibility,
                user.PrivacySettings.FavoriteCollectionsVisibility,
                user.PrivacySettings.PurchasePriceVisibility,
                user.PrivacySettings.PersonalNotesVisibility,
                user.PrivacySettings.PeopleAndLocationsVisibility,
                user.PrivacySettings.MediaAccessVersion));
}
