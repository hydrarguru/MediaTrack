using System.Net;
using System.Text.Json;
using MediaTrack.Client.ViewModels;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class ItemDetailViewModelTests : IDisposable
{
    public void Dispose() => _stub.Dispose();

    private static readonly Guid EntryId = Guid.Parse("0193a1b2-0000-7000-8000-000000000001");
    private static readonly Guid LogId = Guid.Parse("0193a1b2-0000-7000-8000-0000000000aa");
    private readonly string _logsPath = $"/api/library/{EntryId}/logs";
    private readonly StubApi _stub = new();
    private bool _wentBack;

    private static readonly LibraryEntryResponse Heat = new(
        EntryId,
        new CatalogItem(CatalogSource.Tmdb, "949", MediaType.Movie, "Heat", 1995, null, ""),
        LibraryStatus.Planned,
        DateTimeOffset.UnixEpoch
    );

    private static string LogJson(bool spoilers = false) => $$"""
        [{"id":"{{LogId}}","libraryEntryId":"{{EntryId}}","startedOn":"2026-11-01","finishedOn":"2026-11-02",
          "scores":{"story":9,"acting":10},"overallStars":4.8,"review":"**Great**","containsSpoilers":{{spoilers.ToString().ToLowerInvariant()}},
          "updatedAt":"2026-11-02T10:00:00+00:00"}]
        """;

    private async Task<ItemDetailViewModel> LoadedAsync(string logsJson)
    {
        _stub.On("GET", _logsPath, logsJson);
        var vm = new ItemDetailViewModel(await _stub.LoggedInClientAsync(), Heat, () =>
            _wentBack = true
        );
        await vm.LoadCommand.ExecuteAsync(null);
        return vm;
    }

    private string LastBody(string method, string path) =>
        _stub.Requests.Last(r => r.Method.Method == method && r.PathAndQuery == path).Body!;

    [Fact]
    public async Task LoadShowsLogsWithDatesScoresAndOverall()
    {
        var vm = await LoadedAsync(LogJson());

        var log = Assert.Single(vm.Logs);
        Assert.Equal("★ 4.8", log.OverallText);
        Assert.Equal("Story 4.5 · Acting 5", log.ScoresText);
        Assert.Equal("1 Nov 2026 – 2 Nov 2026", log.Dates);
    }

    [Fact]
    public async Task EditorOffersTheCriteriaOfTheItemType()
    {
        var vm = await LoadedAsync("[]");

        Assert.Equal(
            Criteria.For(MediaType.Movie).Select(c => c.Key),
            vm.ScoreInputs.Select(s => s.Criterion.Key)
        );
    }

    [Fact]
    public async Task SavingSendsOnlyRatedCriteriaAsHalfStarsAndClearsTheEditor()
    {
        var vm = await LoadedAsync("[]");
        vm.ScoreInputs.Single(s => s.Criterion.Key == "story").Stars = 4.5;
        vm.FinishedOn = new DateTime(2026, 11, 30);
        vm.Review = "Loved it";
        _stub.On("PUT", "*", "", HttpStatusCode.Created);

        await vm.SaveLogCommand.ExecuteAsync(null);

        var put = _stub.Requests.Last(r => r.Method == HttpMethod.Put);
        Assert.StartsWith($"{_logsPath}/", put.PathAndQuery, StringComparison.Ordinal);
        using var body = JsonDocument.Parse(put.Body!);
        Assert.Equal("""{"story":9}""", body.RootElement.GetProperty("scores").GetRawText());
        Assert.Equal("2026-11-30", body.RootElement.GetProperty("finishedOn").GetString());
        Assert.Equal("", vm.Review);
        Assert.All(vm.ScoreInputs, s => Assert.Null(s.Stars));
        Assert.Equal(2, _stub.Requests.Count(r => r.PathAndQuery == _logsPath));
    }

    [Fact]
    public async Task EditingALogSavesToTheSameId()
    {
        var vm = await LoadedAsync(LogJson());
        _stub.On("PUT", $"{_logsPath}/{LogId}", "");

        vm.EditLogCommand.Execute(vm.Logs[0]);
        Assert.Equal(5, vm.ScoreInputs.Single(s => s.Criterion.Key == "acting").Stars);
        Assert.Equal("**Great**", vm.Review);
        await vm.SaveLogCommand.ExecuteAsync(null);

        Assert.Contains(
            "\"acting\":10",
            LastBody("PUT", $"{_logsPath}/{LogId}"),
            StringComparison.Ordinal
        );
        Assert.Null(vm.EditingLogId);
    }

    [Fact]
    public async Task DeletingALogRemovesIt()
    {
        var vm = await LoadedAsync(LogJson());
        _stub.On("DELETE", $"{_logsPath}/{LogId}", "", HttpStatusCode.NoContent);

        await vm.DeleteLogCommand.ExecuteAsync(vm.Logs[0]);

        Assert.Empty(vm.Logs);
    }

    [Fact]
    public async Task ChangingStatusUpdatesTheLibraryEntry()
    {
        var vm = await LoadedAsync("[]");
        _stub.On("POST", "/api/library", StubApi.Movie("949", "Heat", "Completed"));

        vm.Status = LibraryStatus.Completed;
        await vm.SaveStatusCommand.ExecuteAsync(null);

        var body = LastBody("POST", "/api/library");
        Assert.Contains("\"externalId\":\"949\"", body, StringComparison.Ordinal);
        Assert.Contains("\"status\":\"Completed\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpoilerReviewsStayHiddenUntilRevealed()
    {
        var vm = await LoadedAsync(LogJson(spoilers: true));
        var log = vm.Logs[0];

        Assert.False(log.IsReviewVisible);
        log.IsSpoilerRevealed = true;
        Assert.True(log.IsReviewVisible);
    }

    [Fact]
    public async Task RejectedSaveShowsTheApiMessage()
    {
        var vm = await LoadedAsync("[]");
        _stub.On(
            "PUT",
            "*",
            """{"title":"One or more validation errors occurred.","errors":{"finishedOn":["The finish date can't be before the start date."]}}""",
            HttpStatusCode.BadRequest
        );

        await vm.SaveLogCommand.ExecuteAsync(null);

        Assert.Equal("The finish date can't be before the start date.", vm.Error);
    }

    [Fact]
    public async Task BackReturnsToTheLibrary()
    {
        var vm = await LoadedAsync("[]");

        vm.BackCommand.Execute(null);

        Assert.True(_wentBack);
    }
}
