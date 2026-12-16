using WearDiary.Domain.Common;
using WearDiary.Domain.Exceptions;

namespace WearDiary.Domain.ValueObjects;

/// <summary>
/// Represents a normalized 3-letter ISO 4217 currency code.
/// </summary>
public sealed class CurrencyCode : ValueObject
{
    public string Value { get; }

    private CurrencyCode(string value)
    {
        Value = value;
    }

    public static CurrencyCode Create(string rawCode)
    {
        if (string.IsNullOrWhiteSpace(rawCode))
        {
            throw new DomainException("currency.empty", "Currency code cannot be empty.");
        }

        var normalized = rawCode.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsAsciiLetterUpper))
        {
            throw new DomainException(
                "currency.invalid_format",
                "Currency code must be a 3-letter ISO 4217 code.");
        }

        return new CurrencyCode(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
