using WearDiary.Domain.Common;
using WearDiary.Domain.Exceptions;
using WearDiary.Domain.ValueObjects;

namespace WearDiary.Domain.Tests;

public sealed class CurrencyCodeTests
{
    [Theory]
    [InlineData("usd", "USD")]
    [InlineData(" TRY ", "TRY")]
    [InlineData("eur", "EUR")]
    public void Create_NormalizesValidThreeLetterCode(string input, string expected)
    {
        var code = CurrencyCode.Create(input);
        Assert.Equal(expected, code.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("12A")]
    public void Create_ThrowsDomainException_ForInvalidCode(string input)
    {
        var ex = Assert.Throws<DomainException>(() => CurrencyCode.Create(input));
        Assert.StartsWith("currency.", ex.Code, StringComparison.Ordinal);
    }

    [Fact]
    public void Equality_ComparesByValue()
    {
        var first = CurrencyCode.Create("try");
        var second = CurrencyCode.Create("TRY");
        var other = CurrencyCode.Create("EUR");

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
    }
}

public sealed class EntityDomainEventsTests
{
    private sealed record SampleRaisedEvent(DateTimeOffset OccurredAtUtc) : IDomainEvent;

    private sealed class SampleEntity : Entity
    {
        public SampleEntity()
        {
            Id = Guid.NewGuid();
        }

        public void Trigger() => RaiseDomainEvent(new SampleRaisedEvent(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void RaiseAndClearDomainEvents_WorksCleanly()
    {
        var entity = new SampleEntity();
        entity.Trigger();

        Assert.Single(entity.DomainEvents);

        entity.ClearDomainEvents();
        Assert.Empty(entity.DomainEvents);
    }
}
