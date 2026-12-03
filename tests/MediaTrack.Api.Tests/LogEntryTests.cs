using System.Net;
using System.Net.Http.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class LogEntryTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static readonly SaveLogEntryRequest FirstViewing = new(
        new DateOnly(2026, 11, 1),
        new DateOnly(2026, 11, 1),
        new Dictionary<string, int>
        {
            ["story"] = 9,
            ["acting"] = 10,
            ["rewatchability"] = 6,
        },
        "**Great** heist.",
        ContainsSpoilers: false
    );

    private async Task<(HttpClient Client, Guid EntryId)> MovieInLibraryAsync(string tmdbId)
    {
        var client = await api.CreateOwnerClientAsync();
        var request = new AddToLibraryRequest(
            Guid.CreateVersion7(),
            CatalogSource.Tmdb,
            tmdbId,
            MediaType.Movie,
            LibraryStatus.Completed
        );
        var response = await client.PostAsJsonAsync("/api/library", request, _ct);
        var entry = await response.Content.ReadFromJsonAsync<LibraryEntryResponse>(_ct);
        return (client, entry!.Id);
    }

    private async Task<LogEntryResponse[]> LogsAsync(HttpClient client, Guid entryId) =>
        (await client.GetFromJsonAsync<LogEntryResponse[]>($"/api/library/{entryId}/logs", _ct))!;

    [Fact]
    public async Task SavedLogAppearsWithOverallAverageOfFilledCriteria()
    {
        var (client, entryId) = await MovieInLibraryAsync("201");
        var logId = Guid.CreateVersion7();

        var response = await client.PutAsJsonAsync(
            $"/api/library/{entryId}/logs/{logId}",
            FirstViewing,
            _ct
        );

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var log = Assert.Single(await LogsAsync(client, entryId));
        Assert.Equal(logId, log.Id);
        Assert.Equal(4.2, log.OverallStars);
        Assert.Equal("**Great** heist.", log.Review);
        Assert.Equal(new DateOnly(2026, 11, 1), log.FinishedOn);
    }

    [Fact]
    public async Task SavingTheSameLogAgainUpdatesIt()
    {
        var (client, entryId) = await MovieInLibraryAsync("202");
        var logId = Guid.CreateVersion7();
        await client.PutAsJsonAsync($"/api/library/{entryId}/logs/{logId}", FirstViewing, _ct);

        var response = await client.PutAsJsonAsync(
            $"/api/library/{entryId}/logs/{logId}",
            FirstViewing with
            {
                Scores = new Dictionary<string, int> { ["story"] = 4 },
                ContainsSpoilers = true,
            },
            _ct
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var log = Assert.Single(await LogsAsync(client, entryId));
        Assert.Equal(new Dictionary<string, int> { ["story"] = 4 }, log.Scores);
        Assert.True(log.ContainsSpoilers);
    }

    [Fact]
    public async Task RepeatViewingsAreSeparateLogsNewestFirst()
    {
        var (client, entryId) = await MovieInLibraryAsync("203");
        var second = FirstViewing with
        {
            StartedOn = null,
            FinishedOn = new DateOnly(2026, 11, 20),
        };

        await client.PutAsJsonAsync(
            $"/api/library/{entryId}/logs/{Guid.CreateVersion7()}",
            FirstViewing,
            _ct
        );
        await client.PutAsJsonAsync(
            $"/api/library/{entryId}/logs/{Guid.CreateVersion7()}",
            second,
            _ct
        );

        Assert.Equal(
            [new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 1)],
            (await LogsAsync(client, entryId)).Select(l => l.FinishedOn)
        );
    }

    [Fact]
    public async Task LogWithoutScoresHasNoOverall()
    {
        var (client, entryId) = await MovieInLibraryAsync("204");

        await client.PutAsJsonAsync(
            $"/api/library/{entryId}/logs/{Guid.CreateVersion7()}",
            FirstViewing with
            {
                Scores = new Dictionary<string, int>(),
            },
            _ct
        );

        Assert.Null(Assert.Single(await LogsAsync(client, entryId)).OverallStars);
    }

    [Theory]
    [InlineData("gameplay", 5)]
    [InlineData("story", 0)]
    [InlineData("story", 11)]
    public async Task InvalidScoresAreRejected(string criterion, int score)
    {
        var (client, entryId) = await MovieInLibraryAsync("205");

        var response = await client.PutAsJsonAsync(
            $"/api/library/{entryId}/logs/{Guid.CreateVersion7()}",
            FirstViewing with
            {
                Scores = new Dictionary<string, int> { [criterion] = score },
            },
            _ct
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FinishingBeforeStartingIsRejected()
    {
        var (client, entryId) = await MovieInLibraryAsync("206");

        var response = await client.PutAsJsonAsync(
            $"/api/library/{entryId}/logs/{Guid.CreateVersion7()}",
            FirstViewing with
            {
                FinishedOn = new DateOnly(2026, 10, 1),
            },
            _ct
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeletedLogDisappears()
    {
        var (client, entryId) = await MovieInLibraryAsync("207");
        var logId = Guid.CreateVersion7();
        await client.PutAsJsonAsync($"/api/library/{entryId}/logs/{logId}", FirstViewing, _ct);

        var response = await client.DeleteAsync($"/api/library/{entryId}/logs/{logId}", _ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await LogsAsync(client, entryId));
    }

    [Fact]
    public async Task LogsOfAnUnknownLibraryEntryAreNotFound()
    {
        using var client = await api.CreateOwnerClientAsync();

        var response = await client.PutAsJsonAsync(
            $"/api/library/{Guid.CreateVersion7()}/logs/{Guid.CreateVersion7()}",
            FirstViewing,
            _ct
        );

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ALogIdCannotMoveToAnotherLibraryEntry()
    {
        var (client, firstEntry) = await MovieInLibraryAsync("208");
        var (_, secondEntry) = await MovieInLibraryAsync("209");
        var logId = Guid.CreateVersion7();
        await client.PutAsJsonAsync($"/api/library/{firstEntry}/logs/{logId}", FirstViewing, _ct);

        var response = await client.PutAsJsonAsync(
            $"/api/library/{secondEntry}/logs/{logId}",
            FirstViewing,
            _ct
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task ConcurrentIdenticalLogSavesCreateOneLogWithoutErrors()
    {
        var (client, entryId) = await MovieInLibraryAsync("210");
        var logId = Guid.CreateVersion7();

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 3)
                .Select(_ =>
                    client.PutAsJsonAsync($"/api/library/{entryId}/logs/{logId}", FirstViewing, _ct)
                )
        );

        Assert.All(responses, r =>
            Assert.True(
                r.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK,
                $"Unexpected {r.StatusCode}"
            )
        );
        Assert.Single(await LogsAsync(client, entryId));
    }
}
