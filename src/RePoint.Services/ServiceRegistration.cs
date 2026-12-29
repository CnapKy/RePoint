using Microsoft.Extensions.DependencyInjection;

namespace RePoint.Services;

public static class ServiceRegistration
{
    public static IServiceCollection AddRePointServices(this IServiceCollection services)
    {
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IHandoverPolicy, HandoverPolicy>();
        services.AddScoped<HandoverService>();
        services.AddScoped<AccountService>();
        services.AddScoped<CommunityService>();
        services.AddScoped<ManagementService>();
        return services;
    }
}
