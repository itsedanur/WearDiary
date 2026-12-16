using System.Text.RegularExpressions;
using WearDiary.Domain.Common;
using WearDiary.Domain.Exceptions;

namespace WearDiary.Domain.ValueObjects;

public sealed partial class Username : ValueObject
{
    public const int MinLength = 3;
    public const int MaxLength = 30;

    private static readonly HashSet<string> ReservedUsernames = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "administrator", "root", "system", "support", "help", "weardiary",
        "api", "auth", "oauth", "login", "register", "signup", "signin", "settings",
        "profile", "wardrobe", "outfits", "diary", "planner", "social", "feed",
        "notifications", "privacy", "security", "terms", "legal", "about", "contact",
        "moderator", "mod", "staff", "official", "verified", "null", "undefined", "me"
    };

    public string Value { get; }
    public string Normalized { get; }

    private Username(string value, string normalized)
    {
        Value = value;
        Normalized = normalized;
    }

    public static bool IsReserved(string candidate) =>
        ReservedUsernames.Contains(candidate.Trim());

    public static Username Create(string rawUsername)
    {
        if (string.IsNullOrWhiteSpace(rawUsername))
        {
            throw new DomainException("username.empty", "Username cannot be empty.");
        }

        var trimmed = rawUsername.Trim();
        if (trimmed.Length < MinLength || trimmed.Length > MaxLength)
        {
            throw new DomainException(
                "username.invalid_length",
                $"Username must be between {MinLength} and {MaxLength} characters.");
        }

        if (!AllowedPattern().IsMatch(trimmed) ||
            trimmed.Contains("..", StringComparison.Ordinal) ||
            trimmed.Contains("__", StringComparison.Ordinal))
        {
            throw new DomainException(
                "username.invalid_characters",
                "Username may only contain letters, digits, underscores, or periods, and cannot start or end with a period or underscore.");
        }

        var normalized = trimmed.ToLowerInvariant();
        if (ReservedUsernames.Contains(normalized))
        {
            throw new DomainException("username.reserved", "This username is reserved.");
        }

        return new Username(trimmed, normalized);
    }

    [GeneratedRegex("^[a-zA-Z0-9](?:[a-zA-Z0-9._]*[a-zA-Z0-9])?$", RegexOptions.CultureInvariant)]
    private static partial Regex AllowedPattern();

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Normalized;
    }

    public override string ToString() => Value;
}
