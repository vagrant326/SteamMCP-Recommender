using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SteamMCP.Application;

namespace SteamMCP.Infrastructure.Steam;

public static class SteamInfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddSteamInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SteamOptions>()
            .Configure(options =>
            {
                options.ApiKey = configuration["STEAM_API_KEY"];
                options.CacheEnabled = bool.TryParse(configuration["CACHE_ENABLED"], out var cacheEnabled)
                    ? cacheEnabled
                    : true;
                options.CacheTtlMinutes = int.TryParse(configuration["CACHE_TTL_MINUTES"], out var cacheTtlMinutes)
                    ? cacheTtlMinutes
                    : 15;
                options.BaseUrl = configuration["STEAM_API_BASE_URL"] ?? SteamOptions.DefaultBaseUrl;
            });

        services.AddHttpClient<ISteamApiClient, SteamWebApiClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<SteamOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddSingleton<ISteamProfileService, SteamProfileService>();

        return services;
    }
}