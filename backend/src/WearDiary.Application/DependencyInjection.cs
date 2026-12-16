using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using WearDiary.Application.Abstractions.Security;
using WearDiary.Application.Features.Auth;
using WearDiary.Application.Features.Onboarding;
using WearDiary.Application.Features.System.GetSystemVersion;
using WearDiary.Application.Features.Users;

namespace WearDiary.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<GetSystemVersionQueryValidator>();
        services.AddScoped<GetSystemVersionHandler>();
        services.AddScoped<AuthService>();
        services.AddScoped<UserAccountService>();
        services.AddScoped<OnboardingService>();
        services.AddScoped<IResourceAuthorizationService, ResourceAuthorizationService>();
        return services;
    }
}
