using System.Net;
using System.Net.Http.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class HomeTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static readonly SaveLogEntryRequest Viewing = new(
        null,
        new DateOnly(2026, 11, 20),
        new Dictionary<string, int> { ["story"] = 8 },
        "Good.",
        ContainsSpoilers: false
    );

    private async Task<LibraryEntryResponse> AddAsync(
        HttpClient client,
        CatalogSource source,
        string externalId,
        MediaType type,
        LibraryStatus status
    )
    {
        var response = await client.PostAsJsonAsync(
            "/api/library",
            new AddToLibraryRequest(Guid.CreateVersion7(), source, externalId, type, status),
            _ct
        );
        return (await response.Content.ReadFromJsonAsync<LibraryEntryResponse>(_ct))!;
    }

    private async Task<HomeResponse> HomeAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<HomeResponse>("/api/home", _ct))!;

    [Fact]
    public async Task InProgressListsEveryTypeButNotOtherStatuses()
    {
        using var client = await api.CreateOwnerClientAsync();
        var movie = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "601",
            MediaType.Movie,
            LibraryStatus.InProgress
        );
        var book = await AddAsync(
            client,
            CatalogSource.GoogleBooks,
            "vol602",
            MediaType.Book,
            LibraryStatus.InProgress
        );
        var planned = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "603",
            MediaType.Movie,
            LibraryStatus.Planned
        );

        var home = await HomeAsync(client);

        var ids = home.InProgress.Select(e => e.Id).ToList();
        Assert.Equal([book.Id, movie.Id], ids.Where(id => id == book.Id || id == movie.Id));
        Assert.DoesNotContain(planned.Id, ids);
        Assert.All(home.InProgress, e => Assert.Equal(LibraryStatus.InProgress, e.Status));
    }

    [Fact]
    public async Task InProgressShowsWatchedEpisodeCountAndLastEpisode()
    {
        using var client = await api.CreateOwnerClientAsync();
        var show = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "641",
            MediaType.TvShow,
            LibraryStatus.InProgress
        );
        var mark = new MarkEpisodeRequest(new DateOnly(2026, 11, 30), null);
        foreach (var (season, episode) in new[] { (1, 1), (1, 2), (2, 1) })
        {
            await client.PutAsJsonAsync(
                $"/api/library/{show.Id}/episodes/{season}/{episode}",
                mark,
                _ct
            );
        }

        var home = await HomeAsync(client);

        var progress = Assert.Single(home.EpisodeProgress!, p => p.EntryId == show.Id);
        Assert.Equal(3, progress.WatchedCount);
        Assert.Equal(2, progress.LastSeason);
        Assert.Equal(1, progress.LastEpisode);
    }

    [Fact]
    public async Task MarkingAnEpisodeMovesItsShowToTheFrontOfInProgress()
    {
        using var client = await api.CreateOwnerClientAsync();
        var older = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "651",
            MediaType.TvShow,
            LibraryStatus.InProgress
        );
        var newer = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "652",
            MediaType.TvShow,
            LibraryStatus.InProgress
        );

        await client.PutAsJsonAsync(
            $"/api/library/{older.Id}/episodes/1/1",
            new MarkEpisodeRequest(new DateOnly(2026, 11, 30), null),
            _ct
        );
        var home = await HomeAsync(client);

        Assert.Equal(
            [older.Id, newer.Id],
            home.InProgress.Select(e => e.Id).Where(id => id == older.Id || id == newer.Id)
        );
    }

    [Fact]
    public async Task SavingALogMovesItsEntryToTheFrontOfInProgress()
    {
        using var client = await api.CreateOwnerClientAsync();
        var older = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "661",
            MediaType.Movie,
            LibraryStatus.InProgress
        );
        var newer = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "662",
            MediaType.Movie,
            LibraryStatus.InProgress
        );

        await client.PutAsJsonAsync(
            $"/api/library/{older.Id}/logs/{Guid.CreateVersion7()}",
            Viewing,
            _ct
        );
        var home = await HomeAsync(client);

        Assert.Equal(
            [older.Id, newer.Id],
            home.InProgress.Select(e => e.Id).Where(id => id == older.Id || id == newer.Id)
        );
    }

    [Fact]
    public async Task RecentLogsShowTheNewestFirstWithTheirEntry()
    {
        using var client = await api.CreateOwnerClientAsync();
        var entry = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "611",
            MediaType.Movie,
            LibraryStatus.Completed
        );
        var older = Guid.CreateVersion7();
        var newer = Guid.CreateVersion7();
        await client.PutAsJsonAsync($"/api/library/{entry.Id}/logs/{older}", Viewing, _ct);
        await client.PutAsJsonAsync($"/api/library/{entry.Id}/logs/{newer}", Viewing, _ct);

        var home = await HomeAsync(client);

        Assert.Equal([newer, older], home.RecentLogs.Take(2).Select(r => r.Log.Id));
        Assert.Equal(entry.Id, home.RecentLogs[0].Entry.Id);
        Assert.Equal(entry.Item.Title, home.RecentLogs[0].Entry.Item.Title);
        Assert.Equal(4.0, home.RecentLogs[0].Log.OverallStars);
    }

    [Fact]
    public async Task RemovedEntriesAndTheirLogsAreLeftOut()
    {
        using var client = await api.CreateOwnerClientAsync();
        var entry = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "621",
            MediaType.Movie,
            LibraryStatus.InProgress
        );
        await client.PutAsJsonAsync(
            $"/api/library/{entry.Id}/logs/{Guid.CreateVersion7()}",
            Viewing,
            _ct
        );

        await client.DeleteAsync($"/api/library/{entry.Id}", _ct);
        var home = await HomeAsync(client);

        Assert.DoesNotContain(home.InProgress, e => e.Id == entry.Id);
        Assert.DoesNotContain(home.RecentLogs, r => r.Entry.Id == entry.Id);
    }

    [Fact]
    public async Task RecentLogsAreCappedAtTen()
    {
        using var client = await api.CreateOwnerClientAsync();
        var entry = await AddAsync(
            client,
            CatalogSource.Tmdb,
            "631",
            MediaType.Movie,
            LibraryStatus.Completed
        );
        for (var i = 0; i < 11; i++)
        {
            await client.PutAsJsonAsync(
                $"/api/library/{entry.Id}/logs/{Guid.CreateVersion7()}",
                Viewing,
                _ct
            );
        }

        var home = await HomeAsync(client);

        Assert.Equal(10, home.RecentLogs.Count);
        Assert.All(home.RecentLogs, r => Assert.Equal(entry.Id, r.Entry.Id));
    }

    [Fact]
    public async Task RequiresLogin()
    {
        using var client = api.CreateClient();

        var response = await client.GetAsync("/api/home", _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
