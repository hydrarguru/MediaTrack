using System.Net;
using MediaTrack.Client.ViewModels;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class SearchViewModelTests
{
    private readonly StubApi _stub = new StubApi().On(
        "GET",
        "/api/catalog/movies?query=heat",
        $"[{StubApi.CatalogMovie("949", "Heat", 1995)}]"
    );

    [Fact]
    public async Task SearchShowsCatalogResults()
    {
        var vm = new SearchViewModel(await _stub.LoggedInClientAsync()) { Query = " heat " };

        await vm.SearchCommand.ExecuteAsync(null);

        var result = Assert.Single(vm.Results);
        Assert.Equal("Heat", result.Item.Title);
    }

    [Fact]
    public async Task AddSendsTheChosenStatusAndMarksResultAdded()
    {
        _stub.On(
            "POST",
            "/api/library",
            StubApi.Movie("949", "Heat", "Completed"),
            HttpStatusCode.Created
        );
        var vm = new SearchViewModel(await _stub.LoggedInClientAsync())
        {
            Query = "heat",
            AddAs = LibraryStatus.Completed,
        };
        await vm.SearchCommand.ExecuteAsync(null);

        await vm.AddCommand.ExecuteAsync(vm.Results[0]);

        Assert.True(vm.Results[0].IsAdded);
        var body = _stub
            .Requests.Single(r => r.Method == HttpMethod.Post && r.PathAndQuery == "/api/library")
            .Body!;
        Assert.Contains("\"externalId\":\"949\"", body, StringComparison.Ordinal);
        Assert.Contains("\"status\":\"Completed\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CatalogOutageShowsTheApiMessage()
    {
        _stub.On(
            "GET",
            "/api/catalog/movies?query=heat",
            """{"title":"The movie catalog is unavailable. Try again later."}""",
            HttpStatusCode.BadGateway
        );
        var vm = new SearchViewModel(await _stub.LoggedInClientAsync()) { Query = "heat" };

        await vm.SearchCommand.ExecuteAsync(null);

        Assert.Empty(vm.Results);
        Assert.Equal("The movie catalog is unavailable. Try again later.", vm.Error);
    }

    [Fact]
    public async Task TvSearchUsesTheTvCatalogAndAddsAShow()
    {
        _stub
            .On(
                "GET",
                "/api/catalog/tv?query=thrones",
                """[{"source":"Tmdb","externalId":"1399","type":"TvShow","title":"Thrones","year":2011,"coverUrl":null,"overview":""}]"""
            )
            .On("POST", "/api/library", StubApi.Movie("1399", "Thrones"), HttpStatusCode.Created);
        var vm = new SearchViewModel(await _stub.LoggedInClientAsync())
        {
            Query = "thrones",
            SearchType = SearchViewModel.SearchTypes.Single(t => t.Type == MediaType.TvShow),
        };

        await vm.SearchCommand.ExecuteAsync(null);
        await vm.AddCommand.ExecuteAsync(Assert.Single(vm.Results));

        var body = _stub
            .Requests.Single(r => r.Method == HttpMethod.Post && r.PathAndQuery == "/api/library")
            .Body!;
        Assert.Contains("\"type\":\"TvShow\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BlankQueryDoesNotCallTheApi()
    {
        var vm = new SearchViewModel(await _stub.LoggedInClientAsync()) { Query = "  " };

        await vm.SearchCommand.ExecuteAsync(null);

        Assert.DoesNotContain(_stub.Requests, r =>
            r.PathAndQuery.StartsWith("/api/catalog", StringComparison.Ordinal)
        );
    }
}
