using FluentValidation;
using WearDiary.Application.Abstractions.Clock;
using WearDiary.Application.Common.Validation;

namespace WearDiary.Application.Features.System.GetSystemVersion;

public sealed record GetSystemVersionQuery(string EnvironmentName);

public sealed record SystemVersionDto(
    string Service,
    string Version,
    string Environment,
    string ApiVersion,
    DateTimeOffset UtcTimestamp);

public sealed class GetSystemVersionQueryValidator : AbstractValidator<GetSystemVersionQuery>
{
    public GetSystemVersionQueryValidator()
    {
        RuleFor(x => x.EnvironmentName)
            .NotEmpty()
            .MaximumLength(64);
    }
}

public sealed class GetSystemVersionHandler(
    IDateTimeProvider dateTimeProvider,
    IValidator<GetSystemVersionQuery> validator)
{
    public async Task<SystemVersionDto> HandleAsync(
        GetSystemVersionQuery query,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAppAsync(query, cancellationToken);

        var assemblyVersion = typeof(GetSystemVersionHandler).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

        return new SystemVersionDto(
            Service: "WearDiary.Api",
            Version: assemblyVersion,
            Environment: query.EnvironmentName,
            ApiVersion: "v1",
            UtcTimestamp: dateTimeProvider.UtcNow);
    }
}
