using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace RePoint.Data;

public static class DataRegistration
{
    public static IServiceCollection AddRePointData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<CatalogRepository>();
        services.AddScoped<DirectoryImport>();
        services.AddScoped<IHandoverRepository, HandoverRepository>();
        services.AddScoped<IAccountStore, AccountStore>();
        return services;
    }

    public static IdentityBuilder AddRePointStores(this IdentityBuilder builder)
        => builder.AddEntityFrameworkStores<ApplicationDbContext>();
}
