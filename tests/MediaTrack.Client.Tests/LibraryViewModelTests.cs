using MediaTrack.Client.ViewModels;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class LibraryViewModelTests
{
    private static async Task<LibraryViewModel> LoadedAsync()
    {
        var stub = new StubApi().On(
            "GET",
            "/api/library?type=Movie",
            $"[{StubApi.Movie("2", "Heat", "Completed")},{StubApi.Movie("1", "Alien", "Planned")}]"
        );
        var vm = new LibraryViewModel(await stub.LoggedInClientAsync(), MediaType.Movie);
        await vm.LoadCommand.ExecuteAsync(null);
        return vm;
    }

    private static string[] Titles(LibraryViewModel vm) =>
        vm.Visible.Select(i => i.Entry.Item.Title).ToArray();

    [Fact]
    public async Task LoadShowsEntriesMostRecentFirst()
    {
        var vm = await LoadedAsync();

        Assert.Equal(["Heat", "Alien"], Titles(vm));
    }

    [Fact]
    public async Task StatusFilterShowsOnlyMatchingEntries()
    {
        var vm = await LoadedAsync();

        vm.StatusFilter = LibraryStatus.Planned;

        Assert.Equal(["Alien"], Titles(vm));
    }

    [Fact]
    public async Task SortByTitleOrdersAlphabetically()
    {
        var vm = await LoadedAsync();

        vm.Sort = LibrarySort.Title;

        Assert.Equal(["Alien", "Heat"], Titles(vm));
    }
}
