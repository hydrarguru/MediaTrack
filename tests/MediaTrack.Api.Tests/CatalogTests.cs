using System.Net;
using System.Net.Http.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class CatalogTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task SearchMapsTmdbResultsToCatalogItems()
    {
        using var client = await api.CreateOwnerClientAsync();

        var items = await client.GetFromJsonAsync<CatalogItem[]>(
            "/api/catalog/movies?query=heat",
            _ct
        );

        Assert.NotNull(items);
        Assert.Equal<CatalogItem>(
            [
                new CatalogItem(
                    CatalogSource.Tmdb,
                    "949",
                    MediaType.Movie,
                    "Heat",
                    1995,
                    new Uri("https://image.tmdb.org/t/p/w500/heat.jpg"),
                    "A heist."
                ),
                new CatalogItem(
                    CatalogSource.Tmdb,
                    "5",
                    MediaType.Movie,
                    "Undated",
                    null,
                    null,
                    ""
                ),
            ],
            items
        );
    }

    [Fact]
    public async Task SearchSendsTheReadAccessTokenAsBearer()
    {
        using var client = await api.CreateOwnerClientAsync();

        await client.GetAsync("/api/catalog/movies?query=heat", _ct);

        Assert.Equal($"Bearer {ApiFactory.TmdbToken}", api.Tmdb.AuthorizationHeaders[^1]);
    }

    [Fact]
    public async Task EmptyQueryIsRejected()
    {
        using var client = await api.CreateOwnerClientAsync();

        var response = await client.GetAsync("/api/catalog/movies?query=%20", _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task TmdbOutageReturnsBadGateway()
    {
        using var client = await api.CreateOwnerClientAsync();
        api.Tmdb.IsDown = true;
        try
        {
            var response = await client.GetAsync("/api/catalog/movies?query=heat", _ct);

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        }
        finally
        {
            api.Tmdb.IsDown = false;
        }
    }
}
