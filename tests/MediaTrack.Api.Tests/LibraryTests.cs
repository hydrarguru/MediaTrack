using System.Net;
using System.Net.Http.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class LibraryTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static AddToLibraryRequest Movie(string tmdbId, LibraryStatus status) =>
        new(Guid.CreateVersion7(), CatalogSource.Tmdb, tmdbId, MediaType.Movie, status);

    private async Task<LibraryEntryResponse[]> MoviesAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<LibraryEntryResponse[]>("/api/library?type=Movie", _ct))!;

    [Fact]
    public async Task AddedMovieAppearsInLibraryWithCatalogDetails()
    {
        using var client = await api.CreateOwnerClientAsync();
        var request = Movie("101", LibraryStatus.Planned);

        var response = await client.PostAsJsonAsync("/api/library", request, _ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var entry = Assert.Single(await MoviesAsync(client), e => e.Id == request.Id);
        Assert.Equal(LibraryStatus.Planned, entry.Status);
        Assert.Equal("Movie 101", entry.Item.Title);
        Assert.Equal(2001, entry.Item.Year);
    }

    [Fact]
    public async Task RepeatingTheSameRequestDoesNotDuplicate()
    {
        using var client = await api.CreateOwnerClientAsync();
        var request = Movie("102", LibraryStatus.Planned);

        await client.PostAsJsonAsync("/api/library", request, _ct);
        var repeat = await client.PostAsJsonAsync("/api/library", request, _ct);

        Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);
        Assert.Single(await MoviesAsync(client), e => e.Item.ExternalId == "102");
    }

    [Fact]
    public async Task AddingAnItemAlreadyInLibraryUpdatesItsStatus()
    {
        using var client = await api.CreateOwnerClientAsync();
        var first = Movie("103", LibraryStatus.Planned);
        await client.PostAsJsonAsync("/api/library", first, _ct);

        var response = await client.PostAsJsonAsync(
            "/api/library",
            Movie("103", LibraryStatus.Completed),
            _ct
        );

        var updated = await response.Content.ReadFromJsonAsync<LibraryEntryResponse>(_ct);
        Assert.Equal(first.Id, updated!.Id);
        var entry = Assert.Single(await MoviesAsync(client), e => e.Item.ExternalId == "103");
        Assert.Equal(LibraryStatus.Completed, entry.Status);
    }

    [Fact]
    public async Task ReAddingARemovedItemRestoresTheOriginalEntry()
    {
        using var client = await api.CreateOwnerClientAsync();
        var original = Movie("104", LibraryStatus.Completed);
        await client.PostAsJsonAsync("/api/library", original, _ct);
        var removed = await client.DeleteAsync($"/api/library/{original.Id}", _ct);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.DoesNotContain(await MoviesAsync(client), e => e.Id == original.Id);

        await client.PostAsJsonAsync("/api/library", Movie("104", LibraryStatus.Planned), _ct);

        var restored = Assert.Single(await MoviesAsync(client), e => e.Item.ExternalId == "104");
        Assert.Equal(original.Id, restored.Id);
        Assert.Equal(LibraryStatus.Planned, restored.Status);
    }

    [Fact]
    public async Task CatalogDetailsAreFetchedOncePerItem()
    {
        using var client = await api.CreateOwnerClientAsync();
        await client.PostAsJsonAsync("/api/library", Movie("105", LibraryStatus.Planned), _ct);

        await client.PostAsJsonAsync("/api/library", Movie("105", LibraryStatus.Completed), _ct);

        Assert.Single(api.Tmdb.Requests, uri =>
            uri.AbsolutePath.EndsWith("/movie/105", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task RemovingUnknownEntryReturnsNotFound()
    {
        using var client = await api.CreateOwnerClientAsync();

        var response = await client.DeleteAsync($"/api/library/{Guid.CreateVersion7()}", _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ConcurrentIdenticalAddsCreateOneEntryWithoutErrors()
    {
        using var client = await api.CreateOwnerClientAsync();
        var request = Movie("106", LibraryStatus.Planned);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => client.PostAsJsonAsync("/api/library", request, _ct))
        );

        Assert.All(responses, r =>
            Assert.True(
                r.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK,
                $"Unexpected {r.StatusCode}"
            )
        );
        Assert.Single(await MoviesAsync(client), e => e.Item.ExternalId == "106");
    }

    [Fact]
    public async Task ReusingARemovedEntryIdForAnotherItemIsConflict()
    {
        using var client = await api.CreateOwnerClientAsync();
        var original = Movie("107", LibraryStatus.Planned);
        await client.PostAsJsonAsync("/api/library", original, _ct);
        await client.DeleteAsync($"/api/library/{original.Id}", _ct);

        var response = await client.PostAsJsonAsync(
            "/api/library",
            original with
            {
                ExternalId = "108",
            },
            _ct
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
