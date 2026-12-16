using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using WearDiary.Api.Middleware;
using WearDiary.Domain.Exceptions;

namespace WearDiary.Api.IntegrationTests;

public sealed class ProblemDetailsHandlerTests
{
    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "WearDiary.Api";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public async Task GlobalExceptionHandler_RedactsSensitiveExceptionDetails_InProduction()
    {
        var handler = new GlobalExceptionHandler(
            new StubHostEnvironment(Environments.Production),
            NullLogger<GlobalExceptionHandler>.Instance);

        var context = new DefaultHttpContext();
        context.TraceIdentifier = "trace-prod-secret";
        context.Request.Path = "/api/v1/system/version";
        using var bodyStream = new MemoryStream();
        context.Response.Body = bodyStream;

        var secretException = new InvalidOperationException(
            "Host=10.0.0.1;Password=SuperSecretDbPassword;Path=/etc/secrets/key.pem");

        var handled = await handler.TryHandleAsync(context, secretException, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);

        bodyStream.Position = 0;
        var json = await new StreamReader(bodyStream).ReadToEndAsync();
        using var doc = JsonDocument.Parse(json);

        var detail = doc.RootElement.GetProperty("detail").GetString() ?? string.Empty;
        Assert.DoesNotContain("SuperSecretDbPassword", json, StringComparison.Ordinal);
        Assert.DoesNotContain("/etc/secrets", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Host=10.0.0.1", detail, StringComparison.Ordinal);
        Assert.Equal("trace-prod-secret", doc.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task GlobalExceptionHandler_MapsDomainException_To400ProblemDetails()
    {
        var handler = new GlobalExceptionHandler(
            new StubHostEnvironment(Environments.Production),
            NullLogger<GlobalExceptionHandler>.Instance);

        var context = new DefaultHttpContext();
        context.TraceIdentifier = "trace-domain-400";
        context.Request.Path = "/api/v1/test";
        using var bodyStream = new MemoryStream();
        context.Response.Body = bodyStream;

        var handled = await handler.TryHandleAsync(
            context,
            new DomainException("currency.invalid", "Currency code must be 3 letters."),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(400, context.Response.StatusCode);

        bodyStream.Position = 0;
        var json = await new StreamReader(bodyStream).ReadToEndAsync();
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("Domain Rule Violation", doc.RootElement.GetProperty("title").GetString());
        Assert.Equal("Currency code must be 3 letters.", doc.RootElement.GetProperty("detail").GetString());
    }
}
