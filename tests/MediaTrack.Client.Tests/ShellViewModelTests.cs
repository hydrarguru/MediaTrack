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
    public async Task SidebarListsEverySection()
    {
        var vm = new ShellViewModel(await new StubApi().LoggedInClientAsync());

        Assert.Equal(
            ["Home", "Movies", "TV", "Books", "Games", "Search"],
            vm.Sections.Select(s => s.Name)
        );
    }
}
