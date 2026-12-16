using System.Net.Mail;
using WearDiary.Domain.Common;
using WearDiary.Domain.Exceptions;

namespace WearDiary.Domain.ValueObjects;

public sealed class EmailAddress : ValueObject
{
    public const int MaxLength = 254;

    public string Value { get; }
    public string Normalized { get; }

    private EmailAddress(string value, string normalized)
    {
        Value = value;
        Normalized = normalized;
    }

    public static EmailAddress Create(string rawEmail)
    {
        if (string.IsNullOrWhiteSpace(rawEmail))
        {
            throw new DomainException("email.empty", "Email address cannot be empty.");
        }

        var trimmed = rawEmail.Trim();
        if (trimmed.Length > MaxLength)
        {
            throw new DomainException("email.too_long", "Email address exceeds maximum length.");
        }

        try
        {
            var parsed = new MailAddress(trimmed);
            if (!string.Equals(parsed.Address, trimmed, StringComparison.Ordinal) ||
                !parsed.Host.Contains('.', StringComparison.Ordinal))
            {
                throw new DomainException("email.invalid_format", "Email address format is invalid.");
            }
        }
        catch (FormatException)
        {
            throw new DomainException("email.invalid_format", "Email address format is invalid.");
        }

        var normalized = trimmed.ToLowerInvariant();
        return new EmailAddress(normalized, normalized);
    }

    public static bool IsApplePrivateRelay(string email) =>
        email.Trim().EndsWith("@privaterelay.appleid.com", StringComparison.OrdinalIgnoreCase);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Normalized;
    }

    public override string ToString() => Value;
}
