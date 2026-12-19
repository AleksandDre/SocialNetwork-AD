using Microsoft.Extensions.DependencyInjection;

namespace SocialNetwork.SocialGraph.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddSocialGraphServices(this IServiceCollection services)
    {
        services.AddScoped<IFriendService, FriendService>();
        return services;
    }
}
