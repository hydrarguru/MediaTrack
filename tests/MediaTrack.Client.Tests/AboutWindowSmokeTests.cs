using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class AboutWindowSmokeTests
{
    private static AboutWindow ShowAbout()
    {
        var window = new AboutWindow();
        window.Show();
        return window;
    }

    private static List<Control> Visible(Window window) =>
        window.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible).ToList();

    [AvaloniaFact]
    public void ShowsAppVersionAndAttributions()
    {
        var window = ShowAbout();
        var visible = Visible(window);

        Assert.Contains(visible.OfType<TextBlock>(), t => t.Text == "MediaTrack");
        Assert.Contains(visible.OfType<TextBlock>(), t =>
            t.Text?.StartsWith("Version ", StringComparison.Ordinal) == true
        );
        Assert.Contains(visible.OfType<TextBlock>(), t =>
            t.Text == "Copyright (c) 2026 hydrarguru"
        );
        Assert.Contains(visible.OfType<Image>(), i => i.Name == "TmdbLogo");
        Assert.NotNull(
            Assert.Single(visible.OfType<Image>(), i => i.Name == "PoweredByGoogle").Source
        );
        Assert.Contains(visible.OfType<TextBlock>(), t => t.Text?.Contains("IGDB") == true);
    }

    [AvaloniaFact]
    public void EscapeClosesTheWindow()
    {
        var window = ShowAbout();

        window.RaiseEvent(
            new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape }
        );

        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void IsNotResizable()
    {
        var window = ShowAbout();

        Assert.False(window.CanResize);
    }

    [AvaloniaFact]
    public async Task DesktopShellHasNoAttribution()
    {
        using var stub = new StubApi().On(
            "GET",
            "/api/home",
            """{"inProgress":[],"recentLogs":[]}"""
        );
        var window = new Window
        {
            Width = 1024,
            Height = 800,
            Content = new ShellView
            {
                DataContext = new ShellViewModel(await stub.LoggedInClientAsync(), () => { }),
            },
        };
        window.Show();

        var visuals = window.GetVisualDescendants().OfType<Control>().ToList();
        Assert.DoesNotContain(visuals.OfType<TmdbAttribution>(), _ => true);
        Assert.DoesNotContain(visuals.OfType<Image>(), i => i.Name == "TmdbLogo");
    }

    [AvaloniaFact]
    public async Task SearchResultsHaveNoGoogleAttribution()
    {
        using var stub = new StubApi().On(
            "GET",
            "/api/catalog/books?query=dune",
            """[{"source":"GoogleBooks","externalId":"dune1","type":"Book","title":"Dune","year":1965,"coverUrl":null,"overview":null,"creator":"Frank Herbert"}]"""
        );
        var vm = new SearchViewModel(await stub.LoggedInClientAsync())
        {
            Query = "dune",
            SearchType = SearchViewModel.SearchTypes.Single(t => t.Type == MediaType.Book),
        };
        await vm.SearchCommand.ExecuteAsync(null);
        var window = new Window { Content = new SearchView { DataContext = vm } };
        window.Show();

        var visible = Visible(window);
        Assert.DoesNotContain(visible.OfType<Image>(), i => i.Name == "PoweredByGoogle");
        Assert.Single(visible.OfType<HyperlinkButton>());
    }

    [AvaloniaFact]
    public async Task CompactHomeOffersAboutAndNoAttribution()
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
        Assert.DoesNotContain(home.GetVisualDescendants().OfType<TmdbAttribution>(), _ => true);
        var about = Assert.Single(home.GetVisualDescendants().OfType<Button>(), b =>
            b.Name == "CompactAboutButton"
        );
        Assert.True(about.IsEffectivelyVisible);
    }
}
