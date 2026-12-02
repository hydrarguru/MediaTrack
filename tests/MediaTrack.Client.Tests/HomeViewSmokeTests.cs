using System.Net;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MediaTrack.Client.Controls;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;

namespace MediaTrack.Client.Tests;

public sealed class HomeViewSmokeTests
{
    private static async Task<Window> ShowHomeAsync(string inProgress, double width = 390)
    {
        using var stub = new StubApi().On(
            "GET",
            "/api/home",
            $$"""{"inProgress":[{{inProgress}}],"recentLogs":[]}"""
        );
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());
        await vm.LoadCommand.ExecuteAsync(null);
        var window = new Window
        {
            Width = width,
            Height = 800,
            Content = new HomeView { DataContext = vm },
        };
        window.Show();
        return window;
    }

    private static Window ShowHome(HomeViewModel vm, double width = 1024)
    {
        var window = new Window
        {
            Width = width,
            Height = 800,
            Content = new HomeView { DataContext = vm },
        };
        window.Show();
        return window;
    }

    private static List<string?> VisibleTexts(Window window) =>
        window
            .GetVisualDescendants()
            .OfType<TextBlock>()
            .Where(t => t.IsEffectivelyVisible)
            .Select(t => t.Text)
            .ToList();

    [AvaloniaFact]
    public async Task ShowsInProgressItemsAndEmptyLogHint()
    {
        var window = await ShowHomeAsync(
            $"{StubApi.Movie("949", "Heat", "InProgress")},{StubApi.Movie("2", "Alien", "InProgress")}"
        );

        var texts = VisibleTexts(window);
        Assert.Contains("Alien", texts);
        Assert.Contains("No log entries yet. Open an item to log it.", texts);
        Assert.DoesNotContain(
            "Nothing in progress. Set an item's status to In progress to see it here.",
            texts
        );
        Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b =>
            AutomationProperties.GetName(b) == "Alien, 2000, In progress"
        );
    }

    [AvaloniaFact]
    public async Task HeroShowsOpenButton()
    {
        var window = await ShowHomeAsync(StubApi.Movie("949", "Heat", "InProgress"));

        var texts = VisibleTexts(window);
        Assert.Contains("CONTINUE WATCHING", texts);
        Assert.Contains("Heat", texts);
        Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b =>
            AutomationProperties.GetName(b) == "Open Heat" && b.IsEffectivelyVisible
        );
    }

    [AvaloniaFact]
    public async Task HeroWithoutCoverStaysReadable()
    {
        var window = await ShowHomeAsync(StubApi.Movie("949", "Heat", "InProgress"));

        var hero = window.GetVisualDescendants().OfType<Hero>().Single();
        Assert.Null(hero.Source);
        Assert.True(Application.Current!.TryGetResource("FillBrush", null, out var fill));
        Assert.Same(fill, hero.Background);
    }

    [AvaloniaFact]
    public async Task LongHeroTitleWrapsToThreeLines()
    {
        var title = new string('W', 30) + " " + new string('W', 29);
        var window = await ShowHomeAsync(StubApi.Movie("949", title, "InProgress"), 320);

        var hero = window.GetVisualDescendants().OfType<Hero>().Single();
        var heading = hero.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == title);
        Assert.Equal(3, heading.MaxLines);
        var open = hero.GetVisualDescendants()
            .OfType<Button>()
            .Single(b => AutomationProperties.GetName(b) == $"Open {title}");
        var openBottom = open.TranslatePoint(new Point(0, open.Bounds.Height), hero)!.Value.Y;
        Assert.True(openBottom <= hero.Bounds.Height, $"Open ends at {openBottom}");
    }

    [AvaloniaFact]
    public async Task EmptyHomeShowsLargeTitle()
    {
        var window = await ShowHomeAsync("");

        Assert.Contains("Home", VisibleTexts(window));
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(), b =>
            AutomationProperties.GetName(b)?.StartsWith("Open ", StringComparison.Ordinal) == true
        );
    }

    private const string HomeWithHeat =
        """{"inProgress":[{"id":"0197a000-0000-7000-8000-000000000001","item":{"source":"Tmdb","externalId":"949","type":"Movie","title":"Heat","year":1995,"coverUrl":null,"overview":""},"status":"InProgress","updatedAt":"2026-11-30T10:00:00+00:00"}],"recentLogs":[]}""";

    [AvaloniaFact]
    public async Task HomeShowsASearchBox()
    {
        var window = await ShowHomeAsync("");

        var box = Assert.Single(window.GetVisualDescendants().OfType<TextBox>(), t =>
            AutomationProperties.GetName(t) == "Search by title"
        );
        Assert.True(box.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task SearchingOnHomeHidesTheSectionsAndShowsResults()
    {
        using var stub = new StubApi()
            .On("GET", "/api/home", HomeWithHeat)
            .On(
                "GET",
                "/api/catalog/movies?query=alien",
                $$"""[{{StubApi.CatalogMovie("2", "Alien", 1979)}}]"""
            );
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());
        await vm.LoadCommand.ExecuteAsync(null);
        var window = ShowHome(vm);

        vm.Search.Query = "alien";
        await vm.Search.SearchCommand.ExecuteAsync(null);
        window.UpdateLayout();

        var texts = VisibleTexts(window);
        Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b =>
            b.IsEffectivelyVisible && AutomationProperties.GetName(b) == "Add Alien"
        );
        Assert.DoesNotContain("Recently logged", texts);
    }

    [AvaloniaFact]
    public async Task ClearingTheSearchRestoresTheHomeSections()
    {
        using var stub = new StubApi()
            .On("GET", "/api/home", HomeWithHeat)
            .On(
                "GET",
                "/api/catalog/movies?query=alien",
                $$"""[{{StubApi.CatalogMovie("2", "Alien", 1979)}}]"""
            );
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());
        await vm.LoadCommand.ExecuteAsync(null);
        var window = ShowHome(vm);
        vm.Search.Query = "alien";
        await vm.Search.SearchCommand.ExecuteAsync(null);

        vm.Search.Query = "";
        window.UpdateLayout();

        var texts = VisibleTexts(window);
        Assert.Contains("Recently logged", texts);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Button>(), b =>
            b.IsEffectivelyVisible && AutomationProperties.GetName(b) == "Add Alien"
        );
    }

    [AvaloniaFact]
    public async Task FailedSearchShowsItsErrorInTheSearchArea()
    {
        using var stub = new StubApi()
            .On("GET", "/api/home", """{"inProgress":[],"recentLogs":[]}""")
            .On(
                "GET",
                "/api/catalog/movies?query=heat",
                """{"title":"The movie catalog is unavailable. Try again later."}""",
                HttpStatusCode.BadGateway
            );
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());
        await vm.LoadCommand.ExecuteAsync(null);
        var window = ShowHome(vm);

        vm.Search.Query = "heat";
        await vm.Search.SearchCommand.ExecuteAsync(null);
        window.UpdateLayout();

        Assert.Null(vm.Error);
        Assert.Equal("The movie catalog is unavailable. Try again later.", vm.Search.Error);
        Assert.Contains(VisibleTexts(window), t => t == vm.Search.Error);
    }
}
