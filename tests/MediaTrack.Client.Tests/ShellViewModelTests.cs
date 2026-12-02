using Avalonia;
using MediaTrack.Client.ViewModels;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class ShellViewModelTests
{
    private static async Task<ShellViewModel> ShellAsync(StubApi? stub = null) =>
        new(await (stub ?? new StubApi()).LoggedInClientAsync(), () => { });

    private static StubApi WithHeat() =>
        new StubApi().On("GET", "/api/library?type=Movie", $"[{StubApi.Movie("949", "Heat")}]");

    private static async Task<ItemDetailViewModel> OpenHeatInLibraryAsync(ShellViewModel vm)
    {
        vm.Select(Destination.Library);
        var library = Assert.IsType<LibraryViewModel>(vm.CurrentPage);
        await library.LoadCommand.ExecuteAsync(null);
        library.OpenCommand.Execute(library.Visible[0]);
        return Assert.IsType<ItemDetailViewModel>(vm.CurrentPage);
    }

    [Fact]
    public async Task PageMarginAddsTopInsetForOrdinaryPages()
    {
        var vm = await ShellAsync();
        vm.IsCompact = true;
        vm.Select(Destination.Library);

        vm.SafeArea = new Thickness(0, 47, 0, 34);

        Assert.Equal(16 + 47, vm.PageMargin.Top);
        Assert.Equal(0, vm.PageMargin.Bottom);
        Assert.Equal(86 + 34, vm.ScrollPadding.Bottom);
        Assert.Equal(16, vm.PageMargin.Left);
    }

    [Fact]
    public async Task PageMarginSkipsTopInsetUnderAHero()
    {
        var vm = await ShellAsync(WithHeat());
        vm.IsCompact = true;
        vm.SafeArea = new Thickness(0, 47, 0, 34);

        await OpenHeatInLibraryAsync(vm);

        Assert.Equal(0, vm.PageMargin.Top);
        Assert.Equal(0, vm.PageMargin.Left);
        Assert.Equal(0, vm.PageMargin.Right);
    }

    [Fact]
    public async Task WidePageMarginHasNoTabBarClearance()
    {
        var vm = await ShellAsync();
        vm.IsCompact = false;

        Assert.Equal(20, vm.PageMargin.Bottom);
        Assert.Equal(20, vm.PageMargin.Top);
        Assert.Equal(default, vm.ScrollPadding);
    }

    [Fact]
    public async Task SafeAreaChangeRefreshesInsetDependentMargins()
    {
        var vm = await ShellAsync();
        vm.IsCompact = true;
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.SafeArea = new Thickness(0, 47, 0, 34);

        Assert.Contains(nameof(ShellViewModel.ScrollPadding), changed);
        Assert.Contains(nameof(ShellViewModel.SheetInset), changed);
        Assert.Contains(nameof(ShellViewModel.SidebarMargin), changed);
        Assert.Equal(new Thickness(0, 47, 0, 34), vm.SheetInset);
    }

    [Fact]
    public async Task OpenSheetHidesTabBarAndBackButton()
    {
        var vm = await ShellAsync(WithHeat());
        vm.IsCompact = true;
        var detail = await OpenHeatInLibraryAsync(vm);
        Assert.True(vm.ShowsTabBar);
        Assert.True(vm.ShowsNavigationBar);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        detail.AddLogCommand.Execute(null);

        Assert.False(vm.ShowsTabBar);
        Assert.False(vm.ShowsNavigationBar);
        Assert.Contains(nameof(ShellViewModel.ShowsTabBar), changed);
        Assert.Contains(nameof(ShellViewModel.ShowsNavigationBar), changed);
    }

    [Fact]
    public async Task WideLayoutRespectsSafeArea()
    {
        var vm = await ShellAsync();
        vm.IsCompact = false;

        vm.SafeArea = new Thickness(47, 20, 47, 21);

        Assert.Equal(new Thickness(47, 20, 0, 21), vm.SidebarMargin);
        Assert.Equal(new Thickness(20, 40, 20 + 47, 20 + 21), vm.PageMargin);
        Assert.False(vm.ShowsTabBar);
    }

    [Fact]
    public async Task TabBarSitsAboveTheBottomInset()
    {
        var vm = await ShellAsync();

        vm.SafeArea = new Thickness(0, 47, 0, 34);

        Assert.Equal(16 + 34, vm.TabBarMargin.Bottom);
    }

    [Fact]
    public async Task SidebarListsEveryDestination()
    {
        var vm = await ShellAsync();

        Assert.Equal(
            ["Home", "Search", "Movies", "TV", "Books", "Games"],
            ShellViewModel.SidebarItems.Select(s => s.Name)
        );
    }

    [Fact]
    public async Task SelectingTheSearchSidebarItemShowsSearch()
    {
        var vm = await ShellAsync();

        vm.SelectedSidebarItem = ShellViewModel.SidebarItems.Single(s => s.Name == "Search");

        Assert.IsType<SearchViewModel>(vm.CurrentPage);
        Assert.Equal("Search", vm.SelectedPageItem?.Name);
        Assert.Null(vm.SelectedLibraryItem);
    }

    [Fact]
    public async Task SelectingTheTvSidebarItemShowsLibraryWithTvType()
    {
        var vm = await ShellAsync();

        vm.SelectedSidebarItem = ShellViewModel.SidebarItems.Single(s => s.Name == "TV");

        Assert.Equal(Destination.Library, vm.SelectedDestination);
        Assert.Equal(MediaType.TvShow, vm.LibraryType);
        Assert.Equal(MediaType.TvShow, Assert.IsType<LibraryViewModel>(vm.CurrentPage).Type);
    }

    [Fact]
    public async Task OpeningALibraryItemPushesDetailAndBackReturns()
    {
        var vm = await ShellAsync(WithHeat());
        vm.Select(Destination.Library);
        var library = vm.CurrentPage;

        var detail = await OpenHeatInLibraryAsync(vm);
        Assert.Equal("Heat", detail.Entry.Item.Title);
        Assert.True(vm.CanGoBack);

        detail.BackCommand.Execute(null);
        Assert.Same(library, vm.CurrentPage);
        Assert.False(vm.CanGoBack);
    }

    [Fact]
    public async Task ShellBackCommandPopsTheCurrentStack()
    {
        var vm = await ShellAsync(WithHeat());
        await OpenHeatInLibraryAsync(vm);

        vm.BackCommand.Execute(null);

        Assert.IsType<LibraryViewModel>(vm.CurrentPage);
    }

    [Fact]
    public async Task SwitchingTabsKeepsEachStack()
    {
        var vm = await ShellAsync(WithHeat());
        var detail = await OpenHeatInLibraryAsync(vm);

        vm.Select(Destination.Home);
        Assert.IsType<HomeViewModel>(vm.CurrentPage);
        vm.Select(Destination.Library);

        Assert.Same(detail, vm.CurrentPage);
    }

    [Fact]
    public async Task ReselectingTheCurrentTabPopsToRoot()
    {
        var vm = await ShellAsync(WithHeat());
        await OpenHeatInLibraryAsync(vm);

        vm.Select(Destination.Library);

        Assert.IsType<LibraryViewModel>(vm.CurrentPage);
    }

    [Fact]
    public async Task CrossingBreakpointKeepsStacksAndLibraryType()
    {
        var vm = await ShellAsync(WithHeat());
        var detail = await OpenHeatInLibraryAsync(vm);
        vm.LibraryType = MediaType.Book;
        vm.Select(Destination.Home);
        vm.Select(Destination.Library);
        var page = vm.CurrentPage;

        vm.IsCompact = true;
        vm.IsCompact = false;

        Assert.Same(page, vm.CurrentPage);
        Assert.Equal(MediaType.Book, vm.LibraryType);
        Assert.Equal("Books", vm.SelectedSidebarItem?.Name);
    }

    [Fact]
    public async Task ChangingLibraryTypeKeepsOneLibraryPage()
    {
        var vm = await ShellAsync();
        vm.Select(Destination.Library);
        var library = vm.CurrentPage;

        vm.LibraryType = MediaType.Game;

        Assert.Same(library, vm.CurrentPage);
        Assert.Equal(MediaType.Game, Assert.IsType<LibraryViewModel>(vm.CurrentPage).Type);
    }

    [Fact]
    public async Task PickingAnotherLibraryTypeInTheSidebarLeavesTheOpenItem()
    {
        var vm = await ShellAsync(WithHeat());
        await OpenHeatInLibraryAsync(vm);

        vm.SelectedSidebarItem = ShellViewModel.SidebarItems.Single(s => s.Name == "Games");

        Assert.Equal(MediaType.Game, Assert.IsType<LibraryViewModel>(vm.CurrentPage).Type);
    }

    [Fact]
    public async Task AppStartsOnHomeAndBackFromDetailReturnsThere()
    {
        var stub = new StubApi().On(
            "GET",
            "/api/home",
            $$"""{"inProgress":[{{StubApi.Movie("949", "Heat", "InProgress")}}],"recentLogs":[]}"""
        );
        var vm = await ShellAsync(stub);
        var home = Assert.IsType<HomeViewModel>(vm.CurrentPage);
        await home.LoadCommand.ExecuteAsync(null);

        home.OpenCommand.Execute(home.InProgress[0].Entry);
        var detail = Assert.IsType<ItemDetailViewModel>(vm.CurrentPage);
        Assert.Equal("Heat", detail.Entry.Item.Title);

        detail.BackCommand.Execute(null);
        Assert.Same(home, vm.CurrentPage);
    }

    [Fact]
    public async Task BackIsBlockedWhileASheetIsOpen()
    {
        var vm = await ShellAsync(WithHeat());
        var detail = await OpenHeatInLibraryAsync(vm);
        detail.AddLogCommand.Execute(null);

        Assert.False(vm.BackCommand.CanExecute(null));
        vm.BackCommand.Execute(null);
        Assert.Same(detail, vm.CurrentPage);

        detail.CancelEditCommand.Execute(null);
        Assert.True(vm.BackCommand.CanExecute(null));
    }
}
