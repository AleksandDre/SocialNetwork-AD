using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SocialNetwork.SocialGraph.Entities.Interfaces;
using SocialNetwork.SocialGraph.Repositories.Database;

namespace SocialNetwork.SocialGraph.Repositories;

public static class DependencyInjection
{
    public static IServiceCollection AddSocialGraphRepositories(
        this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SocialGraphDbContext>(
            options => options.UseSqlServer(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
