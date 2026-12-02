using MediaTrack.Client.ViewModels;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class HomeViewModelTests
{
    private static string Log(string id, string? review, bool spoilers) =>
        $$"""{"id":"{{id}}","libraryEntryId":"{{Guid.CreateVersion7()}}","startedOn":null,"finishedOn":"2026-11-20","scores":{"story":8},"overallStars":4.0,"review":{{(review is null ? "null" : $"\"{review}\"")}},"containsSpoilers":{{(spoilers ? "true" : "false")}},"updatedAt":"2026-11-30T10:00:00+00:00"}""";

    private static readonly string HomeJson = $$"""
        {"inProgress":[{{StubApi.Movie("1", "Heat", "InProgress")}},{{StubApi.Movie(
            "2",
            "Alien",
            "InProgress"
        )}}],
         "recentLogs":[{"entry":{{StubApi.Movie("3", "Ran", "Completed")}},"log":{{Log(
            "0197a000-0000-7000-8000-000000000001",
            "Epic.",
            false
        )}}},
                       {"entry":{{StubApi.Movie("4", "Fargo", "Completed")}},"log":{{Log(
            "0197a000-0000-7000-8000-000000000002",
            "The ending!",
            true
        )}}}]}
        """;

    [Fact]
    public async Task LoadShowsInProgressItemsAndRecentLogs()
    {
        var stub = new StubApi().On("GET", "/api/home", HomeJson);
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Heat", "Alien"], vm.InProgress.Select(i => i.Entry.Item.Title));
        Assert.False(vm.ExtendsUnderStatusBar);
        Assert.Equal(["Ran", "Fargo"], vm.RecentLogs.Select(r => r.Entry.Item.Title));
        Assert.Equal(4.0, vm.RecentLogs[0].Log.OverallStars);
    }

    [Theory]
    [InlineData(1, 1, 3, "1 episode watched · last S1E3")]
    [InlineData(7, 2, 5, "7 episodes watched · last S2E5")]
    public void TvCardShowsWatchedEpisodes(int watched, int season, int episode, string expected)
    {
        var entry = TvEntry();

        var item = new LibraryItemViewModel(
            entry,
            new EpisodeProgress(entry.Id, watched, season, episode)
        );

        Assert.Equal(expected, item.ProgressText);
    }

    [Fact]
    public void TvCardWithoutWatchesSaysSo()
    {
        Assert.Equal("No episodes watched yet", new LibraryItemViewModel(TvEntry()).ProgressText);
    }

    [Fact]
    public void NonTvCardShowsLastUpdate()
    {
        var movie = new LibraryEntryResponse(
            Guid.CreateVersion7(),
            new CatalogItem(CatalogSource.Tmdb, "1", MediaType.Movie, "Heat", 1995, null, null),
            LibraryStatus.InProgress,
            new DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero)
        );

        Assert.Equal("Updated Nov 28", new LibraryItemViewModel(movie).ProgressText);
    }

    private static LibraryEntryResponse TvEntry() =>
        new(
            Guid.CreateVersion7(),
            new CatalogItem(
                CatalogSource.Tmdb,
                "9",
                MediaType.TvShow,
                "Severance",
                2022,
                null,
                null
            ),
            LibraryStatus.InProgress,
            DateTimeOffset.UtcNow
        );

    [Fact]
    public async Task NoInProgressWhenNothingIsInProgress()
    {
        var stub = new StubApi().On("GET", "/api/home", """{"inProgress":[],"recentLogs":[]}""");
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Empty(vm.InProgress);
        Assert.False(vm.ExtendsUnderStatusBar);
    }

    [Theory]
    [InlineData(4.5, "Movie · ★ 4.5 · Nov 28")]
    [InlineData(null, "Movie · Nov 28")]
    public void RecentLogMetaJoinsTypeStarsAndDate(double? stars, string expected)
    {
        var log = new LogEntryResponse(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            null,
            new DateOnly(2026, 11, 28),
            new Dictionary<string, int>(),
            stars,
            null,
            false,
            DateTimeOffset.UnixEpoch
        );

        var recent = new RecentLogViewModel(
            new RecentLogResponse(Entry(MediaType.Movie, "Heat"), log)
        );

        Assert.Equal(expected, recent.Meta);
    }

    private static LibraryEntryResponse Entry(MediaType type, string title) =>
        new(
            Guid.CreateVersion7(),
            new CatalogItem(CatalogSource.Tmdb, "1", type, title, 2021, null, null),
            LibraryStatus.InProgress,
            DateTimeOffset.UnixEpoch
        );

    [Fact]
    public async Task ReviewPreviewHidesSpoilers()
    {
        var stub = new StubApi().On("GET", "/api/home", HomeJson);
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Epic.", vm.RecentLogs[0].ReviewPreview);
        Assert.Equal("Review hidden: contains spoilers", vm.RecentLogs[1].ReviewPreview);
    }

    [Fact]
    public async Task OpeningAnItemPassesItsEntryOn()
    {
        var stub = new StubApi().On("GET", "/api/home", HomeJson);
        LibraryEntryResponse? opened = null;
        var vm = new HomeViewModel(await stub.LoggedInClientAsync(), e => opened = e);
        await vm.LoadCommand.ExecuteAsync(null);

        vm.OpenCommand.Execute(vm.RecentLogs[1].Entry);

        Assert.Equal("Fargo", opened?.Item.Title);
    }

    [Fact]
    public async Task UnreachableApiShowsAnError()
    {
        var stub = new StubApi();
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());
        stub.IsUnreachable = true;

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.StartsWith("Can't reach the API", vm.Error, StringComparison.Ordinal);
    }
}
