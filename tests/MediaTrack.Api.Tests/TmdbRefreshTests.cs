using System.Net.Http.Json;
using MediaTrack.Api.Catalog;
using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class TmdbRefreshTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private async Task<LibraryEntryResponse> AddAsync(
        HttpClient client,
        CatalogSource source,
        string externalId,
        MediaType type
    )
    {
        var response = await client.PostAsJsonAsync(
            "/api/library",
            new AddToLibraryRequest(
                Guid.CreateVersion7(),
                source,
                externalId,
                type,
                LibraryStatus.Planned
            ),
            _ct
        );
        return (await response.Content.ReadFromJsonAsync<LibraryEntryResponse>(_ct))!;
    }

    private async Task MakeStaleAsync(CatalogSource source, string externalId)
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db
            .MediaItems.Where(i => i.Source == source && i.ExternalId == externalId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(i => i.FetchedAt, DateTimeOffset.UtcNow.AddDays(-200)),
                _ct
            );
    }

    private async Task<int> RefreshAsync()
    {
        using var scope = api.Services.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<TmdbRefresher>()
            .RefreshStaleAsync(_ct);
    }

    private async Task<string> TitleAsync(HttpClient client, Guid entryId, MediaType type) =>
        (await client.GetFromJsonAsync<LibraryEntryResponse[]>($"/api/library?type={type}", _ct))!
            .Single(e => e.Id == entryId)
            .Item.Title;

    [Fact]
    public async Task StaleTmdbItemsAreFetchedAgain()
    {
        using var client = await api.CreateOwnerClientAsync();
        var entry = await AddAsync(client, CatalogSource.Tmdb, "701", MediaType.Movie);
        await MakeStaleAsync(CatalogSource.Tmdb, "701");
        api.Tmdb.MovieTitles["701"] = "Renamed 701";

        var refreshed = await RefreshAsync();

        Assert.Equal(1, refreshed);
        Assert.Equal("Renamed 701", await TitleAsync(client, entry.Id, MediaType.Movie));
        Assert.Equal(0, await RefreshAsync());
    }

    [Fact]
    public async Task FreshItemsAreLeftAlone()
    {
        using var client = await api.CreateOwnerClientAsync();
        var entry = await AddAsync(client, CatalogSource.Tmdb, "711", MediaType.Movie);
        api.Tmdb.MovieTitles["711"] = "Renamed 711";

        await RefreshAsync();

        Assert.Equal("Movie 711", await TitleAsync(client, entry.Id, MediaType.Movie));
    }

    [Fact]
    public async Task ItemMissingFromTmdbDoesNotStopTheOthers()
    {
        using var client = await api.CreateOwnerClientAsync();
        var missing = await AddAsync(client, CatalogSource.Tmdb, "721", MediaType.Movie);
        var other = await AddAsync(client, CatalogSource.Tmdb, "722", MediaType.Movie);
        await MakeStaleAsync(CatalogSource.Tmdb, "721");
        await MakeStaleAsync(CatalogSource.Tmdb, "722");
        api.Tmdb.MissingMovies.Add("721");
        api.Tmdb.MovieTitles["722"] = "Renamed 722";
        try
        {
            Assert.Equal(1, await RefreshAsync());
        }
        finally
        {
            api.Tmdb.MissingMovies.Remove("721");
        }

        Assert.Equal("Movie 721", await TitleAsync(client, missing.Id, MediaType.Movie));
        Assert.Equal("Renamed 722", await TitleAsync(client, other.Id, MediaType.Movie));
    }

    [Theory]
    [InlineData("timeout")]
    [InlineData("malformed")]
    public async Task TimeoutOrBadResponseDoesNotLoseOtherRefreshes(string failure)
    {
        using var client = await api.CreateOwnerClientAsync();
        var id = failure == "timeout" ? "731" : "741";
        var otherId = failure == "timeout" ? "732" : "742";
        var broken = await AddAsync(client, CatalogSource.Tmdb, id, MediaType.Movie);
        var other = await AddAsync(client, CatalogSource.Tmdb, otherId, MediaType.Movie);
        await MakeStaleAsync(CatalogSource.Tmdb, id);
        await MakeStaleAsync(CatalogSource.Tmdb, otherId);
        var failing = failure == "timeout" ? api.Tmdb.TimingOutMovies : api.Tmdb.MalformedMovies;
        failing.Add(id);
        api.Tmdb.MovieTitles[otherId] = $"Renamed {otherId}";
        try
        {
            await RefreshAsync();
        }
        finally
        {
            failing.Remove(id);
        }

        Assert.Equal($"Movie {id}", await TitleAsync(client, broken.Id, MediaType.Movie));
        Assert.Equal($"Renamed {otherId}", await TitleAsync(client, other.Id, MediaType.Movie));
    }

    [Fact]
    public async Task FailedItemsAreRefreshedAfterHealthyStaleOnes()
    {
        using var client = await api.CreateOwnerClientAsync();
        await AddAsync(client, CatalogSource.Tmdb, "751", MediaType.Movie);
        await AddAsync(client, CatalogSource.Tmdb, "752", MediaType.Movie);
        await MakeStaleAsync(CatalogSource.Tmdb, "751");
        await MakeStaleAsync(CatalogSource.Tmdb, "752");
        api.Tmdb.MissingMovies.Add("751");
        try
        {
            await RefreshAsync();
        }
        finally
        {
            api.Tmdb.MissingMovies.Remove("751");
        }
        await MakeStaleAsync(CatalogSource.Tmdb, "751");
        await MakeStaleAsync(CatalogSource.Tmdb, "752");
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db
                .MediaItems.Where(i => i.ExternalId == "751")
                .ExecuteUpdateAsync(
                    s => s.SetProperty(i => i.FetchedAt, DateTimeOffset.UtcNow.AddDays(-300)),
                    _ct
                );
        }
        api.Tmdb.Requests.Clear();

        await RefreshAsync();

        var order = api
            .Tmdb.Requests.Select(r => r.AbsolutePath[(r.AbsolutePath.LastIndexOf('/') + 1)..])
            .Where(id => id is "751" or "752")
            .ToList();
        Assert.Equal(["752", "751"], order);
    }

    [Fact]
    public async Task OtherCatalogsAreNotRefreshed()
    {
        using var client = await api.CreateOwnerClientAsync();
        await AddAsync(client, CatalogSource.GoogleBooks, "vol731", MediaType.Book);
        await MakeStaleAsync(CatalogSource.GoogleBooks, "vol731");
        var requestsBefore = api.GoogleBooks.Requests.Count;

        await RefreshAsync();

        Assert.Equal(requestsBefore, api.GoogleBooks.Requests.Count);
    }
}
