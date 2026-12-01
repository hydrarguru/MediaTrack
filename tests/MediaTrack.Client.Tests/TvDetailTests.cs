using System.Net;
using System.Text.Json;
using MediaTrack.Client.ViewModels;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class TvDetailTests : IDisposable
{
    private static readonly Guid EntryId = Guid.Parse("0193a1b2-0000-7000-8000-000000000002");
    private static readonly string Today = DateOnly
        .FromDateTime(DateTime.Today)
        .ToString("yyyy-MM-dd", null);
    private readonly string _base = $"/api/library/{EntryId}";
    private readonly StubApi _stub = new();

    public void Dispose() => _stub.Dispose();

    private static LibraryEntryResponse Show(MediaType type = MediaType.TvShow) =>
        new(
            EntryId,
            new CatalogItem(CatalogSource.Tmdb, "1399", type, "Thrones", 2011, null, ""),
            LibraryStatus.InProgress,
            DateTimeOffset.UnixEpoch
        );

    private async Task<ItemDetailViewModel> LoadedAsync(MediaType type = MediaType.TvShow)
    {
        _stub
            .On("GET", $"{_base}/logs", "[]")
            .On(
                "GET",
                $"{_base}/seasons",
                """
                [{"seasonNumber":1,"name":"Season 1","episodeCount":3,"watchedCount":1,"airDate":"2011-04-17"},
                 {"seasonNumber":0,"name":"Specials","episodeCount":1,"watchedCount":0,"airDate":null}]
                """
            )
            .On(
                "GET",
                $"{_base}/seasons/1",
                """
                [{"seasonNumber":1,"episodeNumber":1,"name":"Pilot","airDate":"2011-04-17","runtime":55,"watchedOn":"2026-11-01","note":"Great"},
                 {"seasonNumber":1,"episodeNumber":2,"name":"Two","airDate":null,"runtime":null,"watchedOn":null,"note":null},
                 {"seasonNumber":1,"episodeNumber":3,"name":"Three","airDate":null,"runtime":null,"watchedOn":null,"note":null}]
                """
            );
        var vm = new ItemDetailViewModel(await _stub.LoggedInClientAsync(), Show(type), () => { });
        await vm.LoadCommand.ExecuteAsync(null);
        return vm;
    }

    private async Task<ItemDetailViewModel> SeasonOneOpenAsync()
    {
        var vm = await LoadedAsync();
        vm.SelectedSeason = vm.Seasons[0];
        await vm.LoadEpisodesCommand.ExecutionTask!;
        return vm;
    }

    [Fact]
    public async Task ShowDetailListsSeasonsWithProgress()
    {
        var vm = await LoadedAsync();

        Assert.Equal(
            ["Season 1 · 1/3 watched", "Specials · 0/1 watched"],
            vm.Seasons.Select(s => s.Label)
        );
    }

    [Fact]
    public async Task MovieDetailDoesNotAskForSeasons()
    {
        var vm = await LoadedAsync(MediaType.Movie);

        Assert.False(vm.IsTvShow);
        Assert.DoesNotContain(_stub.Requests, r =>
            r.PathAndQuery.EndsWith("/seasons", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task OpeningASeasonShowsEpisodesWithWatchState()
    {
        var vm = await SeasonOneOpenAsync();

        Assert.Equal(["1. Pilot", "2. Two", "3. Three"], vm.Episodes.Select(e => e.Title));
        Assert.Equal([true, false, false], vm.Episodes.Select(e => e.IsWatched));
        Assert.Equal("Great", vm.Episodes[0].Note);
    }

    [Fact]
    public async Task CheckingAnEpisodeMarksItWatchedToday()
    {
        var vm = await SeasonOneOpenAsync();
        _stub.On("PUT", $"{_base}/episodes/1/2", "", HttpStatusCode.NoContent);

        vm.Episodes[1].IsWatched = true;
        await vm.ToggleEpisodeCommand.ExecuteAsync(vm.Episodes[1]);

        using var body = JsonDocument.Parse(
            _stub.Requests.Last(r => r.Method == HttpMethod.Put).Body!
        );
        Assert.Equal(Today, body.RootElement.GetProperty("watchedOn").GetString());
        Assert.Equal(2, vm.Seasons[0].WatchedCount);
    }

    [Fact]
    public async Task UncheckingAnEpisodeUnmarksIt()
    {
        var vm = await SeasonOneOpenAsync();
        _stub.On("DELETE", $"{_base}/episodes/1/1", "", HttpStatusCode.NoContent);

        vm.Episodes[0].IsWatched = false;
        await vm.ToggleEpisodeCommand.ExecuteAsync(vm.Episodes[0]);

        Assert.Contains(_stub.Requests, r =>
            r.Method == HttpMethod.Delete && r.PathAndQuery == $"{_base}/episodes/1/1"
        );
        Assert.Equal(0, vm.Seasons[0].WatchedCount);
    }

    [Fact]
    public async Task FailedToggleRevertsTheCheckbox()
    {
        var vm = await SeasonOneOpenAsync();
        _stub.On("PUT", $"{_base}/episodes/1/2", """{"title":"Nope"}""", HttpStatusCode.BadRequest);

        vm.Episodes[1].IsWatched = true;
        await vm.ToggleEpisodeCommand.ExecuteAsync(vm.Episodes[1]);

        Assert.False(vm.Episodes[1].IsWatched);
        Assert.Equal("Nope", vm.Error);
        Assert.Equal(1, vm.Seasons[0].WatchedCount);
    }

    [Fact]
    public async Task MarkSeasonWatchedMarksOnlyUnwatchedEpisodes()
    {
        var vm = await SeasonOneOpenAsync();
        _stub.On("PUT", "*", "", HttpStatusCode.NoContent);

        await vm.MarkSeasonWatchedCommand.ExecuteAsync(null);

        Assert.Equal(
            [$"{_base}/episodes/1/2", $"{_base}/episodes/1/3"],
            _stub.Requests.Where(r => r.Method == HttpMethod.Put).Select(r => r.PathAndQuery)
        );
        Assert.All(vm.Episodes, e => Assert.True(e.IsWatched));
        Assert.Equal(3, vm.Seasons[0].WatchedCount);
    }

    [Fact]
    public async Task OpeningAnEpisodeLoadsItsNoteAndDate()
    {
        var vm = await SeasonOneOpenAsync();

        vm.OpenEpisodeCommand.Execute(vm.Episodes[0]);

        Assert.Same(vm.Episodes[0], vm.EditingEpisode);
        Assert.Equal("Great", vm.EpisodeNote);
        Assert.Equal(new DateTime(2026, 11, 1), vm.EpisodeWatchedOn);
        Assert.True(vm.IsAnySheetOpen);
    }

    [Fact]
    public async Task SavingAnEpisodeSendsItsNoteAndDate()
    {
        var vm = await SeasonOneOpenAsync();
        _stub.On("PUT", $"{_base}/episodes/1/3", "", HttpStatusCode.NoContent);
        vm.OpenEpisodeCommand.Execute(vm.Episodes[2]);
        vm.EpisodeNote = "Cliffhanger";
        vm.EpisodeWatchedOn = new DateTime(2026, 10, 5);

        await vm.SaveEpisodeCommand.ExecuteAsync(null);

        using var body = JsonDocument.Parse(
            _stub.Requests.Last(r => r.Method == HttpMethod.Put).Body!
        );
        Assert.Equal("Cliffhanger", body.RootElement.GetProperty("note").GetString());
        Assert.Equal("2026-10-05", body.RootElement.GetProperty("watchedOn").GetString());
        Assert.True(vm.Episodes[2].IsWatched);
        Assert.Equal("Cliffhanger", vm.Episodes[2].Note);
        Assert.Equal(2, vm.Seasons[0].WatchedCount);
        Assert.Null(vm.EditingEpisode);
    }

    [Fact]
    public async Task ClosingTheEpisodeSheetSendsNothing()
    {
        var vm = await SeasonOneOpenAsync();
        vm.OpenEpisodeCommand.Execute(vm.Episodes[2]);

        vm.CloseEpisodeCommand.Execute(null);

        Assert.Null(vm.EditingEpisode);
        Assert.DoesNotContain(_stub.Requests, r => r.Method == HttpMethod.Put);
    }
}
