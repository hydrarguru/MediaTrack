using System.Net.Http.Headers;
using System.Net.Http.Json;
using MediaTrack.Api.Catalog;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace MediaTrack.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Email = "owner@example.com";
    public const string Password = "Owner-password-1";
    public const string TmdbToken = "test-tmdb-token";
    public const string GoogleBooksKey = "test-books-key";
    public const string IgdbClientId = "test-igdb-client";

    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public FakeTmdb Tmdb { get; } = new();
    public FakeGoogleBooks GoogleBooks { get; } = new();
    public FakeIgdb Igdb { get; } = new();

    public async ValueTask InitializeAsync() => await _db.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
        builder.UseSetting("Tmdb:ReadAccessToken", TmdbToken);
        builder.UseSetting("GoogleBooks:ApiKey", GoogleBooksKey);
        builder.UseSetting("Igdb:ClientId", IgdbClientId);
        builder.UseSetting("Igdb:ClientSecret", "test-igdb-secret");
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<TmdbClient>().ConfigurePrimaryHttpMessageHandler(() => Tmdb);
            services
                .AddHttpClient<GoogleBooksClient>()
                .ConfigurePrimaryHttpMessageHandler(() => GoogleBooks);
            services.AddHttpClient<IgdbClient>().ConfigurePrimaryHttpMessageHandler(() => Igdb);
        });
    }

    public async Task<HttpClient> CreateOwnerClientAsync()
    {
        var client = CreateClient();
        await client.PostAsJsonAsync("/api/auth/register", new { Email, Password });
        var login = await client.PostAsJsonAsync("/api/auth/login", new { Email, Password });
        login.EnsureSuccessStatusCode();
        var token = await login.Content.ReadFromJsonAsync<TokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token!.AccessToken
        );
        return client;
    }

    private sealed record TokenResponse(string AccessToken);
}

[CollectionDefinition(nameof(ApiTests))]
public sealed class ApiTests : ICollectionFixture<ApiFactory>;
