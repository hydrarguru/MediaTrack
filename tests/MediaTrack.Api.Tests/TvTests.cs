using System.Net;
using System.Net.Http.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class TvTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private static readonly DateOnly Today = new(2026, 11, 30);

    private async Task<(HttpClient Client, Guid EntryId)> ShowInLibraryAsync(string tmdbId)
    {
        var client = await api.CreateOwnerClientAsync();
        var response = await client.PostAsJsonAsync(
            "/api/library",
            new AddToLibraryRequest(
                Guid.CreateVersion7(),
                CatalogSource.Tmdb,
                tmdbId,
                MediaType.TvShow,
                LibraryStatus.InProgress
            ),
            _ct
        );
        var entry = await response.Content.ReadFromJsonAsync<LibraryEntryResponse>(_ct);
        return (client, entry!.Id);
    }

    private Task<HttpResponseMessage> MarkAsync(
        HttpClient client,
        Guid entryId,
        int season,
        int episode,
        string? note = null
    ) =>
        client.PutAsJsonAsync(
            FormattableString.Invariant($"/api/library/{entryId}/episodes/{season}/{episode}"),
            new MarkEpisodeRequest(Today, note),
            _ct
        );

    private async Task<SeasonSummary[]> SeasonsAsync(HttpClient client, Guid entryId) =>
        (await client.GetFromJsonAsync<SeasonSummary[]>($"/api/library/{entryId}/seasons", _ct))!;

    private async Task<EpisodeResponse[]> EpisodesAsync(
        HttpClient client,
        Guid entryId,
        int season
    ) =>
        (
            await client.GetFromJsonAsync<EpisodeResponse[]>(
                $"/api/library/{entryId}/seasons/{season}",
                _ct
            )
        )!;

    [Fact]
    public async Task SearchMapsTmdbShowsToCatalogItems()
    {
        using var client = await api.CreateOwnerClientAsync();

        var items = await client.GetFromJsonAsync<CatalogItem[]>(
            "/api/catalog/tv?query=thrones",
            _ct
        );

        Assert.NotNull(items);
        Assert.Equal(
            new CatalogItem(
                CatalogSource.Tmdb,
                "1399",
                MediaType.TvShow,
                "Thrones",
                2011,
                new Uri("https://image.tmdb.org/t/p/w500/got.jpg"),
                "Winter."
            ),
            Assert.Single(items)
        );
    }

    [Fact]
    public async Task AddedShowIsListedUnderTvOnly()
    {
        var (client, entryId) = await ShowInLibraryAsync("3001");

        var shows = await client.GetFromJsonAsync<LibraryEntryResponse[]>(
            "/api/library?type=TvShow",
            _ct
        );
        var movies = await client.GetFromJsonAsync<LibraryEntryResponse[]>(
            "/api/library?type=Movie",
            _ct
        );

        Assert.Equal("Show 3001", Assert.Single(shows!, s => s.Id == entryId).Item.Title);
        Assert.DoesNotContain(movies!, m => m.Id == entryId);
    }

    [Fact]
    public async Task SeasonsListRegularSeasonsFirstWithWatchedCounts()
    {
        var (client, entryId) = await ShowInLibraryAsync("3002");
        await MarkAsync(client, entryId, 1, 1);
        await MarkAsync(client, entryId, 1, 2);

        var seasons = await SeasonsAsync(client, entryId);

        Assert.Equal([1, 2, 0], seasons.Select(s => s.SeasonNumber));
        Assert.Equal(new SeasonSummary(1, "Season 1", 3, 2, new DateOnly(2011, 4, 17)), seasons[0]);
    }

    [Fact]
    public async Task EpisodesShowTheirWatchMarks()
    {
        var (client, entryId) = await ShowInLibraryAsync("3003");
        await MarkAsync(client, entryId, 1, 2, "Big twist");

        var episodes = await EpisodesAsync(client, entryId, 1);

        Assert.Equal([1, 2, 3], episodes.Select(e => e.EpisodeNumber));
        Assert.Equal(
            new EpisodeResponse(
                1,
                2,
                "Episode 2",
                new DateOnly(2011, 5, 2),
                55,
                Today,
                "Big twist"
            ),
            episodes[1]
        );
        Assert.Null(episodes[0].WatchedOn);
    }

    [Fact]
    public async Task MarkingAgainUpdatesTheNote()
    {
        var (client, entryId) = await ShowInLibraryAsync("3004");
        await MarkAsync(client, entryId, 1, 1, "First");

        var response = await MarkAsync(client, entryId, 1, 1, "Second");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("Second", (await EpisodesAsync(client, entryId, 1))[0].Note);
    }

    [Fact]
    public async Task UnmarkingAndMarkingAgainWorks()
    {
        var (client, entryId) = await ShowInLibraryAsync("3005");
        await MarkAsync(client, entryId, 2, 1);

        var unmarked = await client.DeleteAsync($"/api/library/{entryId}/episodes/2/1", _ct);
        Assert.Equal(HttpStatusCode.NoContent, unmarked.StatusCode);
        Assert.Null((await EpisodesAsync(client, entryId, 2))[0].WatchedOn);

        await MarkAsync(client, entryId, 2, 1);
        Assert.Equal(Today, (await EpisodesAsync(client, entryId, 2))[0].WatchedOn);
    }

    [Fact]
    public async Task EpisodeTrackingIsOnlyForShows()
    {
        using var client = await api.CreateOwnerClientAsync();
        var movie = await client.PostAsJsonAsync(
            "/api/library",
            new AddToLibraryRequest(
                Guid.CreateVersion7(),
                CatalogSource.Tmdb,
                "3006",
                MediaType.Movie,
                LibraryStatus.Planned
            ),
            _ct
        );
        var entry = await movie.Content.ReadFromJsonAsync<LibraryEntryResponse>(_ct);

        var response = await MarkAsync(client, entry!.Id, 1, 1);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(1, 0, null)]
    [InlineData(1, 1, "too long")]
    public async Task InvalidMarksAreRejected(int season, int episode, string? note)
    {
        var (client, entryId) = await ShowInLibraryAsync("3007");

        var response = await MarkAsync(
            client,
            entryId,
            season,
            episode,
            note is null ? null : new string('x', 501)
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task NegativeSeasonsAreRejected()
    {
        const int season = -5;
        var (client, entryId) = await ShowInLibraryAsync("3008");

        var response = await MarkAsync(client, entryId, season, 1);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MarkingWithoutADateIsRejected()
    {
        var (client, entryId) = await ShowInLibraryAsync("3009");

        var response = await client.PutAsJsonAsync(
            $"/api/library/{entryId}/episodes/1/1",
            new MarkEpisodeRequest(null, null),
            _ct
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadAsStringAsync(_ct);
        Assert.Contains("watchedOn", problem);
    }

    [Fact]
    public async Task UnknownSeasonIsNotFound()
    {
        var (client, entryId) = await ShowInLibraryAsync("3010");
        api.Tmdb.MissingMovies.Add("77");

        try
        {
            var response = await client.GetAsync($"/api/library/{entryId}/seasons/77", _ct);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            api.Tmdb.MissingMovies.Remove("77");
        }
    }

    [Fact]
    public async Task UnknownShowAtTmdbIsNotFound()
    {
        var (client, entryId) = await ShowInLibraryAsync("3011");
        api.Tmdb.MissingMovies.Add("3011");

        try
        {
            var response = await client.GetAsync($"/api/library/{entryId}/seasons", _ct);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            api.Tmdb.MissingMovies.Remove("3011");
        }
    }

    [Fact]
    public async Task UnknownLibraryEntryIsNotFound()
    {
        using var client = await api.CreateOwnerClientAsync();

        var response = await client.GetAsync($"/api/library/{Guid.CreateVersion7()}/seasons", _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ConcurrentIdenticalEpisodeMarksSucceedWithoutErrors()
    {
        var (client, entryId) = await ShowInLibraryAsync("3012");

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => MarkAsync(client, entryId, 1, 1))
        );

        Assert.All(responses, r =>
            Assert.True(r.StatusCode == HttpStatusCode.NoContent, $"Unexpected {r.StatusCode}")
        );
        var seasons = await SeasonsAsync(client, entryId);
        Assert.Equal(1, seasons.Single(s => s.SeasonNumber == 1).WatchedCount);
    }
}
