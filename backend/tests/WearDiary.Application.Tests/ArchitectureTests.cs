using NetArchTest.Rules;

namespace WearDiary.Application.Tests;

public sealed class ArchitectureTests
{
    private static readonly System.Reflection.Assembly DomainAssembly =
        typeof(WearDiary.Domain.Common.Entity).Assembly;

    private static readonly System.Reflection.Assembly ApplicationAssembly =
        typeof(WearDiary.Application.DependencyInjection).Assembly;

    private static readonly System.Reflection.Assembly InfrastructureAssembly =
        typeof(WearDiary.Infrastructure.DependencyInjection).Assembly;

    private static readonly System.Reflection.Assembly ApiAssembly =
        typeof(Program).Assembly;

    [Fact]
    public void Domain_ShouldNotDependOnOuterLayersOrFrameworks()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                ApplicationAssembly.GetName().Name!,
                InfrastructureAssembly.GetName().Name!,
                ApiAssembly.GetName().Name!,
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrApi()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                InfrastructureAssembly.GetName().Name!,
                ApiAssembly.GetName().Name!,
                "Microsoft.EntityFrameworkCore",
                "Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOnApi()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOn(ApiAssembly.GetName().Name!)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    private static string FormatFailures(TestResult result) =>
        result.FailingTypeNames is null
            ? "Architecture rule failed."
            : $"Failing types: {string.Join(", ", result.FailingTypeNames)}";
}
