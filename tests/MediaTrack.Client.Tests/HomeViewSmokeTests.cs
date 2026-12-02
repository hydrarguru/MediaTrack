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
    private const string HomeWithHeat =
        """{"inProgress":[{"id":"0197a000-0000-7000-8000-000000000001","item":{"source":"Tmdb","externalId":"949","type":"Movie","title":"Heat","year":1995,"coverUrl":null,"overview":""},"status":"InProgress","updatedAt":"2026-11-30T10:00:00+00:00"}],"recentLogs":[]}""";

    private static async Task<Window> ShowHomeAsync(string inProgress, double width = 390)
    {
        using var stub = new StubApi().On(
            "GET",
            "/api/home",
            $$"""{"inProgress":[{{inProgress}}],"recentLogs":[]}"""
        );
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());
        await vm.LoadCommand.ExecuteAsync(null);
        return ShowHome(vm, width);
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

    private static List<Button> VisibleProgressCards(Window window) =>
        window
            .GetVisualDescendants()
            .OfType<Button>()
            .Where(b => b.IsEffectivelyVisible && b.Classes.Contains("progress"))
            .ToList();

    [AvaloniaFact]
    public async Task ShowsOneCardPerInProgressItemAndTheEmptyLogHint()
    {
        var window = await ShowHomeAsync(
            $"{StubApi.Movie("949", "Heat", "InProgress")},{StubApi.Movie("2", "Alien", "InProgress")}"
        );

        var cards = VisibleProgressCards(window);
        Assert.Equal(2, cards.Count);
        Assert.All(cards, c => Assert.True(c.Bounds.Height >= 44, $"Card is {c.Bounds.Height}"));
        Assert.Contains(cards, c => AutomationProperties.GetName(c)?.Contains("Heat") == true);
        Assert.Contains(cards, c => AutomationProperties.GetName(c)?.Contains("Alien") == true);
        Assert.Contains("No log entries yet. Open an item to log it.", VisibleTexts(window));
        Assert.DoesNotContain(
            "Nothing in progress. Set an item's status to In progress to see it here.",
            VisibleTexts(window)
        );
    }

    [AvaloniaFact]
    public async Task LongTitlesClampToTwoLines()
    {
        var title = new string('W', 30) + " " + new string('W', 29);
        var window = await ShowHomeAsync(StubApi.Movie("949", title, "InProgress"), 320);

        var card = Assert.Single(window.GetVisualDescendants().OfType<ProgressCard>());
        var heading = card.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == title);
        Assert.True(heading.Bounds.Height <= 50, $"Title is {heading.Bounds.Height} tall");
    }

    [AvaloniaFact]
    public async Task EmptyHomeShowsTheInProgressEmptyState()
    {
        var window = await ShowHomeAsync("");

        Assert.Empty(VisibleProgressCards(window));
        Assert.Contains(
            "Nothing in progress. Set an item's status to In progress to see it here.",
            VisibleTexts(window)
        );
        Assert.Contains("Home", VisibleTexts(window));
    }

    [AvaloniaFact]
    public async Task NextButtonScrollsTheInProgressCards()
    {
        var movies = string.Join(
            ",",
            Enumerable.Range(1, 8).Select(i => StubApi.Movie($"{i}", $"Movie {i}", "InProgress"))
        );
        var window = await ShowHomeAsync(movies, 800);
        window.UpdateLayout();
        var scroller = window
            .GetVisualDescendants()
            .OfType<ScrollViewer>()
            .Single(v => v.Name == "ProgressScroller");
        var next = window
            .GetVisualDescendants()
            .OfType<Button>()
            .Single(b => AutomationProperties.GetName(b) == "Next in progress item");
        Assert.Equal(0, scroller.Offset.X);

        next.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.True(scroller.Offset.X > 0);
    }
}
