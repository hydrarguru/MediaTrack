using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class LibraryViewSmokeTests
{
    [AvaloniaFact]
    public async Task LibraryGridShowsTwoColumnsAt320()
    {
        using var stub = new StubApi().On(
            "GET",
            "/api/library?type=Movie",
            $"[{StubApi.Movie("1", "Heat")},{StubApi.Movie("2", "Alien")},{StubApi.Movie("3", "Ran")}]"
        );
        var vm = new LibraryViewModel(await stub.LoggedInClientAsync(), MediaType.Movie);
        await vm.LoadCommand.ExecuteAsync(null);
        var window = new Window
        {
            Width = 320,
            Height = 800,
            Content = new LibraryView { DataContext = vm },
        };

        window.Show();

        var tops = window
            .GetVisualDescendants()
            .OfType<CoverCard>()
            .Select(c => c.TranslatePoint(default, window)!.Value.Y)
            .ToList();
        Assert.Equal(3, tops.Count);
        Assert.Equal(tops[0], tops[1]);
        Assert.True(tops[2] > tops[0]);
    }

    [AvaloniaFact]
    public async Task CompactHomeShowsTmdbAttribution()
    {
        using var stub = new StubApi().On(
            "GET",
            "/api/home",
            """{"inProgress":[],"recentLogs":[]}"""
        );
        var window = new Window
        {
            Width = 390,
            Height = 800,
            Content = new ShellView
            {
                DataContext = new ShellViewModel(await stub.LoggedInClientAsync(), () => { }),
            },
        };

        window.Show();

        var home = window.GetVisualDescendants().OfType<HomeView>().Single();
        Assert.Contains(home.GetVisualDescendants().OfType<Image>(), i =>
            i.Name == "TmdbLogo" && i.IsEffectivelyVisible
        );
    }
}
