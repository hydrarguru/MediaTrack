using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;

namespace MediaTrack.Client.Tests;

public sealed class HomeViewSmokeTests
{
    [AvaloniaFact]
    public async Task ShowsInProgressItemsAndEmptyLogHint()
    {
        using var stub = new StubApi().On(
            "GET",
            "/api/home",
            $$"""{"inProgress":[{{StubApi.Movie("949", "Heat", "InProgress")}}],"recentLogs":[]}"""
        );
        var vm = new HomeViewModel(await stub.LoggedInClientAsync());
        await vm.LoadCommand.ExecuteAsync(null);
        var window = new Window { Content = new HomeView { DataContext = vm } };

        window.Show();

        var texts = window
            .GetVisualDescendants()
            .OfType<TextBlock>()
            .Where(t => t.IsEffectivelyVisible)
            .Select(t => t.Text)
            .ToList();
        Assert.Contains("Heat", texts);
        Assert.Contains("No log entries yet. Open an item to log it.", texts);
        Assert.DoesNotContain(
            "Nothing in progress. Set an item's status to In progress to see it here.",
            texts
        );
        Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b =>
            AutomationProperties.GetName(b) == "Heat, 2000, In progress"
        );
    }
}
