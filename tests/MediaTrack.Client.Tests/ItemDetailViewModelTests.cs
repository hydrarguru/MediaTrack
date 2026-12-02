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

    [Theory]
    [InlineData(MediaType.Movie, 1995, "MOVIE · 1995")]
    [InlineData(MediaType.TvShow, 2008, "TV SHOW · 2008")]
    [InlineData(MediaType.Book, null, "BOOK")]
    public async Task EyebrowShowsTypeAndYear(MediaType type, int? year, string expected)
    {
        var entry = Heat with { Item = Heat.Item with { Type = type, Year = year } };

        var vm = new ItemDetailViewModel(await _stub.LoggedInClientAsync(), entry, () => { });

        Assert.Equal(expected, vm.Eyebrow);
    }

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

        vm.RequestDeleteCommand.Execute(vm.Logs[0]);
        await vm.ConfirmDeleteCommand.ExecuteAsync(null);

        Assert.Empty(vm.Logs);
        Assert.Null(vm.PendingDelete);
    }

    [Fact]
    public async Task DeleteAsksFirstAndCancelKeepsTheLog()
    {
        var vm = await LoadedAsync(LogJson());

        vm.RequestDeleteCommand.Execute(vm.Logs[0]);
        Assert.Same(vm.Logs[0], vm.PendingDelete);
        Assert.True(vm.IsAnySheetOpen);
        vm.CancelDeleteCommand.Execute(null);

        Assert.DoesNotContain(_stub.Requests, r => r.Method == HttpMethod.Delete);
        Assert.Single(vm.Logs);
        Assert.False(vm.IsAnySheetOpen);
    }

    [Fact]
    public async Task DeletingTheLogBeingEditedClosesTheSheet()
    {
        var vm = await LoadedAsync(LogJson());
        _stub.On("DELETE", $"{_logsPath}/{LogId}", "", HttpStatusCode.NoContent);
        vm.EditLogCommand.Execute(vm.Logs[0]);

        vm.RequestDeleteCommand.Execute(vm.Logs[0]);
        await vm.ConfirmDeleteCommand.ExecuteAsync(null);

        Assert.False(vm.IsLogSheetOpen);
        Assert.Null(vm.EditingLogId);
    }

    [Fact]
    public async Task AddLogOpensAnEmptySheet()
    {
        var vm = await LoadedAsync(LogJson());
        vm.EditLogCommand.Execute(vm.Logs[0]);
        vm.CancelEditCommand.Execute(null);

        vm.AddLogCommand.Execute(null);

        Assert.True(vm.IsLogSheetOpen);
        Assert.Null(vm.EditingLogId);
        Assert.Equal("", vm.Review);
    }

    [Fact]
    public async Task EditLogOpensTheSheetWithItsValues()
    {
        var vm = await LoadedAsync(LogJson());

        vm.EditLogCommand.Execute(vm.Logs[0]);

        Assert.True(vm.IsLogSheetOpen);
        Assert.Equal("**Great**", vm.Review);
    }

    [Fact]
    public async Task SavingClosesTheSheet()
    {
        var vm = await LoadedAsync("[]");
        _stub.On("PUT", $"{_logsPath}/{LogId}", "{}");
        _stub.On("GET", _logsPath, LogJson());
        vm.AddLogCommand.Execute(null);
        vm.EditingLogId = LogId;

        await vm.SaveLogCommand.ExecuteAsync(null);

        Assert.False(vm.IsLogSheetOpen);
    }

    [Fact]
    public async Task FailedSaveKeepsTheSheetOpen()
    {
        var vm = await LoadedAsync("[]");
        _stub.On("PUT", $"{_logsPath}/{LogId}", """{"title":"Bad"}""", HttpStatusCode.BadRequest);
        vm.AddLogCommand.Execute(null);
        vm.EditingLogId = LogId;
        vm.Review = "Draft";

        await vm.SaveLogCommand.ExecuteAsync(null);

        Assert.True(vm.IsLogSheetOpen);
        Assert.Equal("Draft", vm.Review);
    }

    [Fact]
    public async Task CancelClosesTheSheetAndResetsTheEditor()
    {
        var vm = await LoadedAsync(LogJson());
        vm.EditLogCommand.Execute(vm.Logs[0]);

        vm.CancelEditCommand.Execute(null);

        Assert.False(vm.IsLogSheetOpen);
        Assert.Null(vm.EditingLogId);
        Assert.Equal("", vm.Review);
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

    [Fact]
    public async Task ClearRemovesAScoreAndTheDates()
    {
        var vm = await LoadedAsync(LogJson());
        vm.EditLogCommand.Execute(vm.Logs[0]);

        vm.ScoreInputs[0].ClearCommand.Execute(null);
        vm.ClearStartedOnCommand.Execute(null);
        vm.ClearFinishedOnCommand.Execute(null);

        Assert.Null(vm.ScoreInputs[0].Stars);
        Assert.Null(vm.StartedOn);
        Assert.Null(vm.FinishedOn);
    }
}
