using MediaTrack.Client.ViewModels;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class ShellViewModelTests
{
    [Fact]
    public async Task SelectingMoviesShowsTheMovieLibrary()
    {
        var vm = new ShellViewModel(await new StubApi().LoggedInClientAsync());

        vm.SelectedSection = vm.Sections.Single(s => s.Name == "Movies");

        var page = Assert.IsType<LibraryViewModel>(vm.CurrentPage);
        Assert.Equal(MediaType.Movie, page.Type);
    }

    [Fact]
    public async Task OpeningALibraryItemShowsItsDetailAndBackReturns()
    {
        var stub = new StubApi().On(
            "GET",
            "/api/library?type=Movie",
            $"[{StubApi.Movie("949", "Heat")}]"
        );
        var vm = new ShellViewModel(await stub.LoggedInClientAsync());
        vm.SelectedSection = vm.Sections.Single(s => s.Name == "Movies");
        var library = Assert.IsType<LibraryViewModel>(vm.CurrentPage);
        await library.LoadCommand.ExecuteAsync(null);

        library.OpenCommand.Execute(library.Visible[0]);
        var detail = Assert.IsType<ItemDetailViewModel>(vm.CurrentPage);
        Assert.Equal("Heat", detail.Entry.Item.Title);

        detail.BackCommand.Execute(null);
        Assert.Same(library, vm.CurrentPage);
    }

    [Fact]
    public async Task AppStartsOnHomeAndBackFromDetailReturnsThere()
    {
        var stub = new StubApi().On(
            "GET",
            "/api/home",
            $$"""{"inProgress":[{{StubApi.Movie("949", "Heat", "InProgress")}}],"recentLogs":[]}"""
        );
        var vm = new ShellViewModel(await stub.LoggedInClientAsync());
        var home = Assert.IsType<HomeViewModel>(vm.CurrentPage);
        await home.LoadCommand.ExecuteAsync(null);

        home.OpenCommand.Execute(home.InProgress[0].Entry);
        var detail = Assert.IsType<ItemDetailViewModel>(vm.CurrentPage);
        Assert.Equal("Heat", detail.Entry.Item.Title);

        detail.BackCommand.Execute(null);
        Assert.Same(home, vm.CurrentPage);
    }

    [Fact]
    public async Task SelectingTvShowsTheShowLibrary()
    {
        var vm = new ShellViewModel(await new StubApi().LoggedInClientAsync());

        vm.SelectedSection = vm.Sections.Single(s => s.Name == "TV");

        Assert.Equal(MediaType.TvShow, Assert.IsType<LibraryViewModel>(vm.CurrentPage).Type);
    }

    [Fact]
    public async Task SelectingBooksShowsTheBookLibrary()
    {
        var vm = new ShellViewModel(await new StubApi().LoggedInClientAsync());

        vm.SelectedSection = vm.Sections.Single(s => s.Name == "Books");

        Assert.Equal(MediaType.Book, Assert.IsType<LibraryViewModel>(vm.CurrentPage).Type);
    }

    [Fact]
    public async Task SelectingGamesShowsTheGameLibrary()
    {
        var vm = new ShellViewModel(await new StubApi().LoggedInClientAsync());

        vm.SelectedSection = vm.Sections.Single(s => s.Name == "Games");

        Assert.Equal(MediaType.Game, Assert.IsType<LibraryViewModel>(vm.CurrentPage).Type);
    }

    [Fact]
    public async Task SidebarListsEverySection()
    {
        var vm = new ShellViewModel(await new StubApi().LoggedInClientAsync());

        Assert.Equal(
            ["Home", "Movies", "TV", "Books", "Games", "Search"],
            vm.Sections.Select(s => s.Name)
        );
    }
}
