using System.Net;
using System.Net.Http.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class GameTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task SearchMapsGamesToCatalogItems()
    {
        using var client = await api.CreateOwnerClientAsync();

        var items = await client.GetFromJsonAsync<CatalogItem[]>(
            "/api/catalog/games?query=zelda",
            _ct
        );

        Assert.NotNull(items);
        Assert.Equal<CatalogItem>(
            [
                new(
                    CatalogSource.Igdb,
                    "1025",
                    MediaType.Game,
                    "Zelda",
                    2018,
                    new Uri("https://images.igdb.com/igdb/image/upload/t_cover_big/co1abc.jpg"),
                    "Hero.",
                    "Nintendo EAD"
                ),
                new(CatalogSource.Igdb, "7", MediaType.Game, "Bare", null, null, null, null),
            ],
            items
        );
    }

    [Fact]
    public async Task SearchSendsCredentialsAndAQuotedSearch()
    {
        using var client = await api.CreateOwnerClientAsync();

        await client.GetAsync("/api/catalog/games?query=say%20%22hi%22", _ct);

        var (request, body) = api.Igdb.GameRequests[^1];
        Assert.Equal("https://api.igdb.com/v4/games", request.RequestUri!.ToString());
        Assert.Equal(ApiFactory.IgdbClientId, request.Headers.GetValues("Client-ID").Single());
        Assert.Equal("Bearer igdb-access-token", request.Headers.Authorization!.ToString());
        Assert.Contains("search \"say hi\";", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SearchSkipsBundlesModsAndDlc()
    {
        using var client = await api.CreateOwnerClientAsync();

        await client.GetAsync("/api/catalog/games?query=zelda", _ct);

        Assert.Contains(
            "where version_parent = null & game_type = (0,2,4,8,9,10,11);",
            api.Igdb.GameRequests[^1].Body,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task AccessTokenIsReused()
    {
        using var client = await api.CreateOwnerClientAsync();

        await client.GetAsync("/api/catalog/games?query=zelda", _ct);
        await client.GetAsync("/api/catalog/games?query=mario", _ct);

        Assert.Equal(1, api.Igdb.TokenRequests);
    }

    [Fact]
    public async Task SearchWithoutResultsIsEmpty()
    {
        using var client = await api.CreateOwnerClientAsync();

        var items = await client.GetFromJsonAsync<CatalogItem[]>(
            "/api/catalog/games?query=nothing",
            _ct
        );

        Assert.Empty(items!);
    }

    [Fact]
    public async Task OutageReturnsBadGateway()
    {
        using var client = await api.CreateOwnerClientAsync();
        api.Igdb.IsDown = true;
        try
        {
            var response = await client.GetAsync("/api/catalog/games?query=zelda", _ct);

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        }
        finally
        {
            api.Igdb.IsDown = false;
        }
    }

    [Fact]
    public async Task AddedGameIsListedWithItsDevelopers()
    {
        using var client = await api.CreateOwnerClientAsync();
        var request = new AddToLibraryRequest(
            Guid.CreateVersion7(),
            CatalogSource.Igdb,
            "501",
            MediaType.Game,
            LibraryStatus.InProgress
        );

        var response = await client.PostAsJsonAsync("/api/library", request, _ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var games = await client.GetFromJsonAsync<LibraryEntryResponse[]>(
            "/api/library?type=Game",
            _ct
        );
        var game = Assert.Single(games!, g => g.Id == request.Id).Item;
        Assert.Equal("Game 501", game.Title);
        Assert.Equal("Studio A, Studio B", game.Creator);
        Assert.Equal(2010, game.Year);
    }

    [Theory]
    [InlineData("404")]
    [InlineData("not-a-number")]
    public async Task UnknownGameIsRejected(string externalId)
    {
        using var client = await api.CreateOwnerClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/library",
            new AddToLibraryRequest(
                Guid.CreateVersion7(),
                CatalogSource.Igdb,
                externalId,
                MediaType.Game,
                LibraryStatus.Planned
            ),
            _ct
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
