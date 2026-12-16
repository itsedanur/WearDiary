using WearDiary.Domain.Enums;
using WearDiary.Domain.Exceptions;

namespace WearDiary.Domain.Entities;

public sealed class UserProfile
{
    public Guid UserId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string? LastName { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public string? Bio { get; private set; }
    public string? City { get; private set; }
    public string? AvatarStorageKey { get; private set; }
    public string? AvatarThumbnailStorageKey { get; private set; }
    public int AvatarMediaVersion { get; private set; }
    public OnboardingStep OnboardingCurrentStep { get; private set; }
    public bool OnboardingCompleted { get; private set; }
    public DateTimeOffset? OnboardingCompletedAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private UserProfile()
    {
    }

    public static UserProfile CreateInitial(
        Guid userId,
        string firstName,
        string? lastName,
        DateTimeOffset utcNow)
    {
        var cleanFirst = firstName.Trim();
        if (string.IsNullOrWhiteSpace(cleanFirst) || cleanFirst.Length > 80)
        {
            throw new DomainException("profile.invalid_first_name", "First name must be between 1 and 80 characters.");
        }

        var cleanLast = string.IsNullOrWhiteSpace(lastName) ? null : lastName.Trim();
        if (cleanLast is not null && cleanLast.Length > 80)
        {
            throw new DomainException("profile.invalid_last_name", "Last name cannot exceed 80 characters.");
        }

        var display = cleanLast is null ? cleanFirst : $"{cleanFirst} {cleanLast}";

        return new UserProfile
        {
            UserId = userId,
            FirstName = cleanFirst,
            LastName = cleanLast,
            DisplayName = display.Length > 120 ? display[..120] : display,
            AvatarMediaVersion = 1,
            OnboardingCurrentStep = OnboardingStep.Welcome,
            OnboardingCompleted = false,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };
    }

    public void UpdateProfile(
        string? displayName,
        string? firstName,
        string? lastName,
        string? bio,
        string? city,
        DateTimeOffset utcNow)
    {
        if (firstName is not null)
        {
            var trimmed = firstName.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > 80)
            {
                throw new DomainException("profile.invalid_first_name", "First name must be between 1 and 80 characters.");
            }
            FirstName = trimmed;
        }

        if (lastName is not null)
        {
            var trimmed = lastName.Trim();
            if (trimmed.Length > 80)
            {
                throw new DomainException("profile.invalid_last_name", "Last name cannot exceed 80 characters.");
            }
            LastName = trimmed.Length == 0 ? null : trimmed;
        }

        if (displayName is not null)
        {
            var trimmed = displayName.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > 120)
            {
                throw new DomainException("profile.invalid_display_name", "Display name must be between 1 and 120 characters.");
            }
            DisplayName = trimmed;
        }

        if (bio is not null)
        {
            var trimmed = bio.Trim();
            if (trimmed.Length > 500)
            {
                throw new DomainException("profile.invalid_bio", "Bio cannot exceed 500 characters.");
            }
            Bio = trimmed.Length == 0 ? null : trimmed;
        }

        if (city is not null)
        {
            var trimmed = city.Trim();
            if (trimmed.Length > 100)
            {
                throw new DomainException("profile.invalid_city", "City cannot exceed 100 characters.");
            }
            City = trimmed.Length == 0 ? null : trimmed;
        }

        UpdatedAtUtc = utcNow;
    }

    public void SetAvatar(string storageKey, string thumbnailStorageKey, DateTimeOffset utcNow)
    {
        AvatarStorageKey = storageKey;
        AvatarThumbnailStorageKey = thumbnailStorageKey;
        AvatarMediaVersion++;
        UpdatedAtUtc = utcNow;
    }

    public void ClearAvatar(DateTimeOffset utcNow)
    {
        AvatarStorageKey = null;
        AvatarThumbnailStorageKey = null;
        AvatarMediaVersion++;
        UpdatedAtUtc = utcNow;
    }

    public void AdvanceOnboardingStep(OnboardingStep step, DateTimeOffset utcNow)
    {
        if (!OnboardingCompleted)
        {
            OnboardingCurrentStep = step;
            UpdatedAtUtc = utcNow;
        }
    }

    public void CompleteOnboarding(DateTimeOffset utcNow)
    {
        OnboardingCurrentStep = OnboardingStep.Completed;
        OnboardingCompleted = true;
        OnboardingCompletedAtUtc ??= utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void ClearPersonalData(DateTimeOffset utcNow)
    {
        FirstName = "Deleted";
        LastName = null;
        DisplayName = "Deleted User";
        Bio = null;
        City = null;
        AvatarStorageKey = null;
        AvatarThumbnailStorageKey = null;
        AvatarMediaVersion++;
        UpdatedAtUtc = utcNow;
    }
}
