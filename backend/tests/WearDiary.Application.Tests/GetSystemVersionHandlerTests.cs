using WearDiary.Application.Abstractions.Clock;
using WearDiary.Application.Common.Errors;
using WearDiary.Application.Features.System.GetSystemVersion;

namespace WearDiary.Application.Tests;

public sealed class GetSystemVersionHandlerTests
{
    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    [Fact]
    public async Task HandleAsync_ReturnsExpectedMetadata_WhenQueryIsValid()
    {
        var fixedTime = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
        var handler = new GetSystemVersionHandler(
            new FixedClock(fixedTime),
            new GetSystemVersionQueryValidator());

        var result = await handler.HandleAsync(
            new GetSystemVersionQuery("Development"),
            CancellationToken.None);

        Assert.Equal("WearDiary.Api", result.Service);
        Assert.Equal("Development", result.Environment);
        Assert.Equal("v1", result.ApiVersion);
        Assert.Equal(fixedTime, result.UtcTimestamp);
    }

    [Fact]
    public async Task HandleAsync_ThrowsRequestValidationException_WhenEnvironmentIsBlank()
    {
        var handler = new GetSystemVersionHandler(
            new FixedClock(DateTimeOffset.UtcNow),
            new GetSystemVersionQueryValidator());

        var ex = await Assert.ThrowsAsync<RequestValidationException>(() =>
            handler.HandleAsync(new GetSystemVersionQuery(""), CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("EnvironmentName"));
    }
}
