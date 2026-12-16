using WearDiary.Domain.Exceptions;
using WearDiary.Domain.ValueObjects;

namespace WearDiary.Domain.Entities;

public sealed class UserSettings
{
    public Guid UserId { get; private set; }
    public string PreferredLanguage { get; private set; } = "en";
    public string TimezoneId { get; private set; } = "UTC";
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private UserSettings()
    {
    }

    public static UserSettings CreateDefault(
        Guid userId,
        string? preferredLanguage,
        string? timezoneId,
        DateTimeOffset utcNow)
    {
        var settings = new UserSettings
        {
            UserId = userId,
            UpdatedAtUtc = utcNow
        };
        settings.Update(
            NormalizeLanguageOrFallback(preferredLanguage),
            NormalizeTimezoneOrFallback(timezoneId),
            utcNow);
        return settings;
    }

    public void Update(string? preferredLanguage, string? timezoneId, DateTimeOffset utcNow)
    {
        if (preferredLanguage is not null)
        {
            var normalized = preferredLanguage.Trim().ToLowerInvariant();
            if (!OnboardingCatalog.SupportedLanguages.Contains(normalized))
            {
                throw new DomainException("settings.unsupported_language", "Language must be 'en' or 'tr'.");
            }
            PreferredLanguage = normalized;
        }

        if (timezoneId is not null)
        {
            var trimmed = timezoneId.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > 64 ||
                !TimeZoneInfo.TryFindSystemTimeZoneById(trimmed, out var zone) || (!zone.HasIanaId && trimmed != "UTC"))
            {
                throw new DomainException("settings.invalid_timezone", "Timezone identifier is invalid.");
            }
            TimezoneId = trimmed;
        }

        UpdatedAtUtc = utcNow;
    }

    private static string NormalizeLanguageOrFallback(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "en";
        }

        var twoLetter = raw.Trim().ToLowerInvariant();
        if (twoLetter.StartsWith("tr", StringComparison.Ordinal))
        {
            return "tr";
        }
        return OnboardingCatalog.SupportedLanguages.Contains(twoLetter) ? twoLetter : "en";
    }

    private static string NormalizeTimezoneOrFallback(string? raw) =>
        string.IsNullOrWhiteSpace(raw) || raw.Trim().Length > 64 ? "UTC" : raw.Trim();
}
