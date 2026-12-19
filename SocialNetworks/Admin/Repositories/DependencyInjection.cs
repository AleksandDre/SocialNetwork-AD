using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SocialNetwork.Admin.Repositories;

public static class DependencyInjection
{
    public static IServiceCollection AddAdminRepositories<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        services.AddScoped<DbContext>(sp => sp.GetRequiredService<TDbContext>());
        services.AddScoped<IAdminAuditRepository, AdminAuditRepository>();
        services.AddScoped<IAdminUserRepository, AdminUserRepository>();
        return services;
    }
}
