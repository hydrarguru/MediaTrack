using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using MediaTrack.Client.Controls;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;

namespace MediaTrack.Client.Tests;

public sealed class ShellViewSmokeTests
{
    private static readonly string[] StatusLabels = ["Checking…", "Connected", "API unavailable"];

    private static async Task<(Window Window, ShellViewModel Vm)> ShowAsync(
        double width,
        StubApi? stub = null,
        Action? onLoggedOut = null
    )
    {
        var vm = new ShellViewModel(
            await (stub ?? new StubApi()).LoggedInClientAsync(),
            onLoggedOut ?? (() => { })
        );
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
    public async Task WideWindowShowsSidebarWithoutAttribution()
    {
        var (window, vm) = await ShowAsync(1024);

        Assert.False(vm.IsCompact);
        Assert.True(Named<Control>(window, "Sidebar").IsEffectivelyVisible);
        Assert.False(Named<Control>(window, "TabBar").IsEffectivelyVisible);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Image>(), i =>
            i.Name == "TmdbLogo"
        );
    }

    [AvaloniaFact]
    public async Task SidebarItemsHaveIcons()
    {
        var (window, _) = await ShowAsync(1024);

        var items = window.GetVisualDescendants().OfType<ListBoxItem>().ToList();
        Assert.Equal(6, items.Count);
        Assert.All(items, item =>
        {
            var icon = Assert.Single(item.GetVisualDescendants().OfType<Icon>());
            Assert.NotNull(icon.Data);
            Assert.True(item.Bounds.Height >= 44, $"Item is {item.Bounds.Height} tall");
        });
    }

    [AvaloniaFact]
    public async Task SidebarSelectionIsAccentPill()
    {
        var (window, _) = await ShowAsync(1024);
        var app = Application.Current!;
        Assert.True(app.TryGetResource("FillBrush", null, out var fill));
        Assert.True(app.TryGetResource("AccentTextBrush", null, out var accent));

        var selected = Named<Control>(window, "Sidebar")
            .GetVisualDescendants()
            .OfType<ListBoxItem>()
            .Single(i => i.IsSelected);
        var presenter = selected
            .GetVisualDescendants()
            .OfType<ContentPresenter>()
            .First(p => p.Name == "PART_ContentPresenter");

        Assert.Same(fill, presenter.Background);
        Assert.Same(accent, presenter.Foreground);
        Assert.Equal(new CornerRadius(999), presenter.CornerRadius);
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
    public async Task NarrowTabBarFloatsAsCenteredPill()
    {
        var (window, _) = await ShowAsync(390);

        var tabBar = Named<Border>(window, "TabBar");

        Assert.Equal(Avalonia.Layout.HorizontalAlignment.Center, tabBar.HorizontalAlignment);
        Assert.True(tabBar.Bounds.Width < 390);
        Assert.True(tabBar.CornerRadius.TopLeft >= tabBar.Bounds.Height / 2);
        var bottom = tabBar.TranslatePoint(new Point(0, tabBar.Bounds.Height), window)!.Value.Y;
        Assert.True(bottom <= window.Bounds.Height - 16, $"Pill bottom at {bottom}");
    }

    [AvaloniaFact]
    public async Task SelectedTabUsesSelectedPill()
    {
        var (window, _) = await ShowAsync(390);
        Assert.True(
            Application.Current!.TryGetResource("TabBarSelectedBrush", null, out var selected)
        );

        var tabs = Named<Border>(window, "TabBar").GetVisualDescendants().OfType<RadioButton>();
        foreach (var tab in tabs)
        {
            var presenter = tab.GetVisualDescendants()
                .OfType<ContentPresenter>()
                .First(p => p.Name == "PART_ContentPresenter");
            if (tab.IsChecked == true)
            {
                Assert.Same(selected, presenter.Background);
            }
            else
            {
                Assert.True(presenter.Background is null or ISolidColorBrush { Color.A: 0 });
            }
        }
    }

    [AvaloniaFact]
    public async Task TabBarFollowsThemeLive()
    {
        var app = Application.Current!;
        var original = app.RequestedThemeVariant;
        try
        {
            app.RequestedThemeVariant = ThemeVariant.Light;
            var (window, _) = await ShowAsync(390);
            var tabBar = Named<Border>(window, "TabBar");
            var light = Assert.IsAssignableFrom<ISolidColorBrush>(tabBar.Background).Color;

            app.RequestedThemeVariant = ThemeVariant.Dark;
            window.UpdateLayout();

            Assert.True(
                app.TryGetResource("TabBarBackgroundColor", ThemeVariant.Dark, out var dark)
            );
            var now = Assert.IsAssignableFrom<ISolidColorBrush>(tabBar.Background).Color;
            Assert.NotEqual(light, now);
            Assert.Equal(dark, now);
        }
        finally
        {
            app.RequestedThemeVariant = original;
        }
    }

    [AvaloniaFact]
    public async Task LastRowScrollsAbovePill()
    {
        var logs = string.Join(
            ",",
            Enumerable
                .Range(1, 8)
                .Select(i =>
                    $$$"""{"entry":{{{StubApi.Movie($"{i}", $"Film {i}", "Completed")}}},"log":{"id":"{{{Guid.CreateVersion7()}}}","libraryEntryId":"{{{Guid.CreateVersion7()}}}","startedOn":null,"finishedOn":"2026-11-20","scores":{},"overallStars":null,"review":null,"containsSpoilers":false,"updatedAt":"2026-11-30T10:00:00+00:00"}}"""
                )
        );
        var stub = new StubApi().On(
            "GET",
            "/api/home",
            $$"""{"inProgress":[],"recentLogs":[{{logs}}]}"""
        );
        var (window, vm) = await ShowAsync(390, stub);
        await ((HomeViewModel)vm.CurrentPage).LoadCommand.ExecuteAsync(null);
        window.UpdateLayout();

        var home = window.GetVisualDescendants().OfType<HomeView>().Single();
        var scroller = home.GetVisualDescendants().OfType<ScrollViewer>().First();
        scroller.ScrollToEnd();
        window.UpdateLayout();

        var content = Assert.IsAssignableFrom<Control>(scroller.Content);
        var rowBottom = content
            .TranslatePoint(new Point(0, content.Bounds.Height), window)!
            .Value.Y;
        var tabBar = Named<Border>(window, "TabBar");
        var pillTop = tabBar.TranslatePoint(new Point(0, 0), window)!.Value.Y;
        Assert.True(rowBottom <= pillTop, $"Content ends at {rowBottom}, pill starts at {pillTop}");
    }

    [AvaloniaFact]
    public async Task AccountMenuOffersAboutAndLogOut()
    {
        var loggedOut = false;
        var (window, _) = await ShowAsync(1024, onLoggedOut: () => loggedOut = true);

        var button = Assert.Single(window.GetVisualDescendants().OfType<Button>(), b =>
            b.Name == "AccountButton"
        );
        Assert.True(button.IsEffectivelyVisible);
        Assert.Equal("Account", AutomationProperties.GetName(button));
        Assert.True(button.Bounds.Height >= 44, $"Button is {button.Bounds.Height} tall");

        var flyout = Assert.IsType<MenuFlyout>(button.Flyout);
        flyout.ShowAt(button);
        window.UpdateLayout();

        var items = flyout.Items.OfType<MenuItem>().ToList();
        Assert.Contains(items, i => (string?)i.Header == "About MediaTrack");
        var logOut = Assert.Single(items, i => (string?)i.Header == "Log out");
        logOut.Command!.Execute(null);
        Assert.True(loggedOut);
    }

    [AvaloniaFact]
    public async Task WideWindowShowsConnectionStatus()
    {
        var (window, _) = await ShowAsync(1024, new StubApi().On("GET", "/health", "Healthy"));

        var label = Named<TextBlock>(window, "ConnectionLabel");
        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (label.Text != "Connected" && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        Assert.True(label.IsEffectivelyVisible);
        Assert.Contains(label.Text, StatusLabels);
        Assert.Equal("Connected", label.Text);
    }

    [AvaloniaFact]
    public async Task CompactWindowHidesSidebarStatus()
    {
        var (window, _) = await ShowAsync(400);

        Assert.False(Named<TextBlock>(window, "ConnectionLabel").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task SidebarItemsAreSpacedApart()
    {
        var (window, _) = await ShowAsync(1024);

        var items = Named<DockPanel>(window, "Sidebar")
            .GetVisualDescendants()
            .OfType<ListBoxItem>()
            .OrderBy(i => i.TranslatePoint(default, window)!.Value.Y)
            .ToList();

        Assert.Equal(6, items.Count);
        Assert.All(items, i => Assert.True(i.Bounds.Height >= 44, $"Item is {i.Bounds.Height}"));
        for (var i = 1; i < items.Count; i++)
        {
            var gap =
                items[i].TranslatePoint(default, window)!.Value.Y
                - items[i - 1].TranslatePoint(default, window)!.Value.Y
                - items[i - 1].Bounds.Height;
            Assert.True(gap >= 4, $"Gap before item {i} is {gap}");
        }
    }

    [AvaloniaFact]
    public async Task SeparatorSitsBetweenPagesAndLibrarySections()
    {
        var (window, _) = await ShowAsync(1024);

        var sidebar = Named<DockPanel>(window, "Sidebar");
        var separator = Assert.Single(sidebar.GetVisualChildren().OfType<Separator>());
        var items = sidebar.GetVisualDescendants().OfType<ListBoxItem>().ToList();
        var search = items.Single(i =>
            i.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Search")
        );
        var movies = items.Single(i =>
            i.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Movies")
        );
        var y = separator.TranslatePoint(default, window)!.Value.Y;
        Assert.True(search.TranslatePoint(default, window)!.Value.Y < y);
        Assert.True(y < movies.TranslatePoint(default, window)!.Value.Y);
    }

    [AvaloniaFact]
    public async Task BackButtonStaysReachableAcrossBreakpoint()
    {
        var stub = new StubApi().On(
            "GET",
            "/api/library?type=Movie",
            $"[{StubApi.Movie("949", "Heat")}]"
        );
        var (window, vm) = await ShowAsync(1024, stub);
        vm.Select(Destination.Library);
        var library = Assert.IsType<LibraryViewModel>(vm.CurrentPage);
        await library.LoadCommand.ExecuteAsync(null);
        library.OpenCommand.Execute(library.Visible[0]);

        foreach (var width in new[] { 1024.0, 390, 1024 })
        {
            window.Width = width;
            window.UpdateLayout();
            var back = Named<Button>(window, "BackButton");
            Assert.True(back.IsEffectivelyVisible, $"Back hidden at {width}");
            var topLeft = back.TranslatePoint(new Point(0, 0), window)!.Value;
            Assert.True(
                new Rect(window.Bounds.Size).Intersects(new Rect(topLeft, back.Bounds.Size)),
                $"Back off screen at {width}"
            );
        }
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
