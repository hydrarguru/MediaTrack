using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;

namespace MediaTrack.Client.Tests;

public sealed class ShellViewSmokeTests
{
    private static async Task<(Window Window, ShellViewModel Vm)> ShowAsync(
        double width,
        StubApi? stub = null
    )
    {
        var vm = new ShellViewModel(await (stub ?? new StubApi()).LoggedInClientAsync());
        var window = new Window
        {
            Width = width,
            Height = 800,
            Content = new ShellView { DataContext = vm },
        };
        window.Show();
        return (window, vm);
    }

    private static T Named<T>(Window window, string name)
        where T : Control => window.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    [AvaloniaFact]
    public async Task WideWindowShowsSidebarWithTmdbLogo()
    {
        var (window, vm) = await ShowAsync(1024);

        Assert.False(vm.IsCompact);
        Assert.True(Named<Control>(window, "Sidebar").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "TabBar").IsEffectivelyVisible);
        var logo = window
            .GetVisualDescendants()
            .OfType<Image>()
            .Single(i => i.Name == "TmdbLogo" && i.IsEffectivelyVisible);
        Assert.NotNull(logo.Source);
    }

    [AvaloniaFact]
    public async Task NarrowWindowShowsTabBar()
    {
        var (window, vm) = await ShowAsync(390);

        Assert.True(vm.IsCompact);
        Assert.False(Named<Control>(window, "Sidebar").IsEffectivelyVisible);
        var tabBar = Named<Control>(window, "TabBar");
        Assert.True(tabBar.IsEffectivelyVisible);
        Assert.Equal(
            ["Home", "Library", "Search"],
            tabBar.GetVisualDescendants().OfType<RadioButton>().Select(AutomationProperties.GetName)
        );
    }

    [AvaloniaFact]
    public async Task BackButtonAppearsOnlyWhenThereIsSomewhereToGoBackTo()
    {
        var stub = new StubApi().On(
            "GET",
            "/api/library?type=Movie",
            $"[{StubApi.Movie("949", "Heat")}]"
        );
        var (window, vm) = await ShowAsync(1024, stub);
        Assert.False(Named<Button>(window, "BackButton").IsEffectivelyVisible);

        vm.Select(Destination.Library);
        var library = Assert.IsType<LibraryViewModel>(vm.CurrentPage);
        await library.LoadCommand.ExecuteAsync(null);
        library.OpenCommand.Execute(library.Visible[0]);
        window.UpdateLayout();

        Assert.True(Named<Button>(window, "BackButton").IsEffectivelyVisible);
    }
}
