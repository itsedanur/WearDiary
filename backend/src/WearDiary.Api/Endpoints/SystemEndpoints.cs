using Asp.Versioning;
using Asp.Versioning.Builder;
using WearDiary.Application.Features.System.GetSystemVersion;

namespace WearDiary.Api.Endpoints;

public static class SystemEndpoints
{
    public static void MapSystemEndpoints(this WebApplication app, ApiVersionSet versionSet)
    {
        var group = app.MapGroup("/api/v{version:apiVersion}/system")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(new ApiVersion(1, 0))
            .WithTags("System")
            .RequireRateLimiting("DefaultApiPolicy");

        group.MapGet("/version", async (
            IHostEnvironment environment,
            GetSystemVersionHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetSystemVersionQuery(environment.EnvironmentName),
                cancellationToken);

            return Results.Ok(result);
        })
        .WithName("GetSystemVersion")
        .Produces<SystemVersionDto>(StatusCodes.Status200OK);
    }
}
