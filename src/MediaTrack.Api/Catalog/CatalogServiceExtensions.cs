using System.Net.Http.Headers;

namespace MediaTrack.Api.Catalog;

public static class CatalogServiceExtensions
{
    public static void AddCatalogClients(this IServiceCollection services)
    {
        services.AddHttpClient<TmdbClient>(
            (provider, http) =>
            {
                var token = provider.GetRequiredService<IConfiguration>()["Tmdb:ReadAccessToken"]
                    ?? throw new InvalidOperationException(
                        "Tmdb:ReadAccessToken is not configured. See docs/setup.md."
                    );
                http.BaseAddress = TmdbClient.BaseAddress;
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                    "Bearer",
                    token
                );
            }
        );
        services.AddHttpClient<GoogleBooksClient>(http =>
            http.BaseAddress = GoogleBooksClient.BaseAddress
        );
        services.AddScoped<TmdbRefresher>();
        services.AddHostedService<TmdbRefreshService>();
        services.AddSingleton<IgdbClient.TokenCache>();
        services.AddHttpClient<IgdbClient>();
    }
}
