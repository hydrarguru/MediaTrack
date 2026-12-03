using System.Net;
using System.Net.Http.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class BookTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task SearchMapsVolumesToCatalogItems()
    {
        using var client = await api.CreateOwnerClientAsync();

        var items = await client.GetFromJsonAsync<CatalogItem[]>(
            "/api/catalog/books?query=dune",
            _ct
        );

        Assert.NotNull(items);
        Assert.Equal<CatalogItem>(
            [
                new(
                    CatalogSource.GoogleBooks,
                    "dune1",
                    MediaType.Book,
                    "Dune: Deluxe Edition",
                    1965,
                    new Uri("https://books.google.com/t.jpg"),
                    "A desert planet.",
                    "Frank Herbert"
                ),
                new(
                    CatalogSource.GoogleBooks,
                    "anon2",
                    MediaType.Book,
                    "Untitled Notes",
                    2005,
                    null,
                    null,
                    null
                ),
            ],
            items
        );
    }

    [Fact]
    public async Task SearchSendsTheApiKeyInAHeaderAndAsksForBooksOnly()
    {
        using var client = await api.CreateOwnerClientAsync();

        await client.GetAsync("/api/catalog/books?query=dune", _ct);

        var query = api.GoogleBooks.Requests[^1].Query;
        Assert.Equal(ApiFactory.GoogleBooksKey, api.GoogleBooks.ApiKeys[^1]);
        Assert.DoesNotContain("key=", query, StringComparison.Ordinal);
        Assert.Contains("printType=books", query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SearchWithoutResultsIsEmpty()
    {
        using var client = await api.CreateOwnerClientAsync();

        var items = await client.GetFromJsonAsync<CatalogItem[]>(
            "/api/catalog/books?query=nothing",
            _ct
        );

        Assert.Empty(items!);
    }

    [Fact]
    public async Task OutageReturnsBadGateway()
    {
        using var client = await api.CreateOwnerClientAsync();
        api.GoogleBooks.IsDown = true;
        try
        {
            var response = await client.GetAsync("/api/catalog/books?query=dune", _ct);

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        }
        finally
        {
            api.GoogleBooks.IsDown = false;
        }
    }

    [Fact]
    public async Task AddedBookIsListedWithItsAuthors()
    {
        using var client = await api.CreateOwnerClientAsync();
        var request = new AddToLibraryRequest(
            Guid.CreateVersion7(),
            CatalogSource.GoogleBooks,
            "vol401",
            MediaType.Book,
            LibraryStatus.InProgress
        );

        var response = await client.PostAsJsonAsync("/api/library", request, _ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var books = await client.GetFromJsonAsync<LibraryEntryResponse[]>(
            "/api/library?type=Book",
            _ct
        );
        var book = Assert.Single(books!, b => b.Id == request.Id).Item;
        Assert.Equal("Book vol401", book.Title);
        Assert.Equal("A. Writer, B. Writer", book.Creator);
        Assert.Equal(2010, book.Year);
    }

    [Fact]
    public async Task MismatchedSourceAndTypeIsRejected()
    {
        using var client = await api.CreateOwnerClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/library",
            new AddToLibraryRequest(
                Guid.CreateVersion7(),
                CatalogSource.GoogleBooks,
                "vol402",
                MediaType.Movie,
                LibraryStatus.Planned
            ),
            _ct
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
