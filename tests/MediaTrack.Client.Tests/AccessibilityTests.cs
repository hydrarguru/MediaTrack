using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using MediaTrack.Client.Services;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class AccessibilityTests
{
    private static readonly Guid EntryId = Guid.Parse("0193a1b2-0000-7000-8000-000000000003");
    private static readonly string LongTitle = new('W', 120);

    public static TheoryData<string> Pages =>
        [
            "Login",
            "ShellWide",
            "ShellCompact",
            "Home",
            "Library",
            "Search",
            "Detail",
            "DetailSheet",
        ];

    [AvaloniaTheory]
    [MemberData(nameof(Pages))]
    public async Task EveryFocusableControlHasAName(string page)
    {
        var window = Show(await BuildAsync(page), 1024);

        var unnamed = window
            .GetLogicalDescendants()
            .OfType<Control>()
            .Where(c => c.Focusable && c.IsEffectivelyVisible && c.TemplatedParent is null)
            .Where(c => c is not ListBoxItem and not ComboBoxItem and not ScrollViewer)
            .Where(c => !HasName(c))
            .Select(c => $"{c.GetType().Name} {c.Name}")
            .ToList();

        Assert.Empty(unnamed);
    }

    [AvaloniaTheory]
    [InlineData("Detail")]
    [InlineData("Search")]
    public async Task LongTitlesStayOnScreenAt320(string page)
    {
        var window = Show(await BuildAsync(page, LongTitle), 320);

        var offscreen = window
            .GetVisualDescendants()
            .OfType<Button>()
            .Where(b => b.IsEffectivelyVisible && b.TemplatedParent is null)
            .Where(b => b.TranslatePoint(new Point(b.Bounds.Width, 0), window)!.Value.X > 320.5)
            .Select(b => AutomationProperties.GetName(b) ?? b.Content?.ToString())
            .ToList();

        Assert.Empty(offscreen);
    }

    [AvaloniaFact]
    public async Task EscapeClosesTheOpenSheet()
    {
        var vm = await DetailAsync("Thrones");
        var view = new ItemDetailView { DataContext = vm };
        Show(view, 1024);
        vm.AddLogCommand.Execute(null);

        view.RaiseEvent(
            new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape }
        );

        Assert.False(vm.IsAnySheetOpen);
    }

    [AvaloniaFact]
    public async Task EditorValuesSurviveRebuildingTheView()
    {
        var vm = await DetailAsync("Thrones");
        Show(new ItemDetailView { DataContext = vm }, 1024);
        vm.AddLogCommand.Execute(null);
        vm.Review = "Draft";

        var window = Show(new ItemDetailView { DataContext = vm }, 390);

        Assert.True(vm.IsLogSheetOpen);
        Assert.Contains(window.GetVisualDescendants().OfType<TextBox>(), t =>
            t.Text == "Draft" && t.IsEffectivelyVisible
        );
    }

    [AvaloniaFact]
    public async Task SaveErrorsShowInsideTheOpenSheet()
    {
        var vm = await DetailAsync("Thrones");
        var window = Show(new ItemDetailView { DataContext = vm }, 390);
        vm.AddLogCommand.Execute(null);

        vm.Error = "The finish date can't be before the start date.";
        window.UpdateLayout();

        var sheet = window
            .GetVisualDescendants()
            .OfType<Border>()
            .Single(b => b.Name == "LogSheet");
        Assert.Contains(sheet.GetVisualDescendants().OfType<TextBlock>(), t =>
            t.Text == vm.Error && t.IsEffectivelyVisible
        );
    }

    private static bool HasName(Control control) =>
        !string.IsNullOrWhiteSpace(AutomationProperties.GetName(control))
        || control is ContentControl { Content: string text } && !string.IsNullOrWhiteSpace(text)
        || control is CheckBox { Content: string };

    private static Window Show(Control content, double width)
    {
        var window = new Window
        {
            Width = width,
            Height = 900,
            Content = content,
        };
        window.Show();
        return window;
    }

    private static async Task<Control> BuildAsync(string page, string title = "Thrones")
    {
        switch (page)
        {
            case "Login":
                var settings = new SettingsStore(
                    Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())
                );
                return new MainView
                {
                    DataContext = new MainViewModel(new ApiClient(new HttpClient()), settings),
                };
            case "ShellWide":
            case "ShellCompact":
                var shell = new ShellView
                {
                    DataContext = new ShellViewModel(
                        await HomeStub().LoggedInClientAsync(),
                        () => { }
                    ),
                };
                return page == "ShellWide" ? shell : new Border { Width = 390, Child = shell };
            case "Home":
                var home = new HomeViewModel(await HomeStub().LoggedInClientAsync());
                await home.LoadCommand.ExecuteAsync(null);
                return new HomeView { DataContext = home };
            case "Library":
                var stub = new StubApi().On(
                    "GET",
                    "/api/library?type=Movie",
                    $"[{StubApi.Movie("949", "Heat")}]"
                );
                var library = new LibraryViewModel(
                    await stub.LoggedInClientAsync(),
                    MediaType.Movie
                );
                await library.LoadCommand.ExecuteAsync(null);
                return new LibraryView { DataContext = library };
            case "Search":
                var search = new SearchViewModel(await SearchStub(title).LoggedInClientAsync())
                {
                    Query = "dune",
                    SearchType = SearchViewModel.SearchTypes.Single(t => t.Type == MediaType.Book),
                };
                await search.SearchCommand.ExecuteAsync(null);
                return new SearchView { DataContext = search };
            default:
                var detail = await DetailAsync(title);
                if (page == "DetailSheet")
                {
                    detail.AddLogCommand.Execute(null);
                }
                return new ItemDetailView { DataContext = detail };
        }
    }

    private static StubApi HomeStub() =>
        new StubApi().On(
            "GET",
            "/api/home",
            $$"""{"inProgress":[{{StubApi.Movie("949", "Heat", "InProgress")}}],"recentLogs":[]}"""
        );

    private static StubApi SearchStub(string title) =>
        new StubApi().On(
            "GET",
            "/api/catalog/books?query=dune",
            $$"""[{"source":"GoogleBooks","externalId":"dune1","type":"Book","title":"{{title}}","year":1965,"coverUrl":null,"overview":"Spice","creator":"Frank Herbert"}]"""
        );

    private static async Task<ItemDetailViewModel> DetailAsync(string title)
    {
        var stub = new StubApi()
            .On(
                "GET",
                $"/api/library/{EntryId}/logs",
                $$"""
                [{"id":"{{Guid.CreateVersion7()}}","libraryEntryId":"{{EntryId}}","startedOn":null,"finishedOn":"2026-11-02",
                  "scores":{"story":9},"overallStars":4.5,"review":"Good","containsSpoilers":true,
                  "updatedAt":"2026-11-02T10:00:00+00:00"}]
                """
            )
            .On(
                "GET",
                $"/api/library/{EntryId}/seasons",
                """[{"seasonNumber":1,"name":"Season 1","episodeCount":1,"watchedCount":0,"airDate":null}]"""
            )
            .On(
                "GET",
                $"/api/library/{EntryId}/seasons/1",
                """[{"seasonNumber":1,"episodeNumber":1,"name":"Pilot","airDate":null,"runtime":null,"watchedOn":null,"note":"Wow"}]"""
            );
        var entry = new LibraryEntryResponse(
            EntryId,
            new CatalogItem(CatalogSource.Tmdb, "1399", MediaType.TvShow, title, 2011, null, ""),
            LibraryStatus.InProgress,
            DateTimeOffset.UnixEpoch
        );
        var vm = new ItemDetailViewModel(await stub.LoggedInClientAsync(), entry, () => { });
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedSeason = vm.Seasons[0];
        await vm.LoadEpisodesCommand.ExecutionTask!;
        return vm;
    }
}
