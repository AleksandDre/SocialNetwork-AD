using Microsoft.Extensions.DependencyInjection;

namespace SocialNetwork.Admin.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddAdminServices(this IServiceCollection services)
    {
        services.AddScoped<IAdminService, AdminService>();
        return services;
    }
}
