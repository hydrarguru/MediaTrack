using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Markdown.Avalonia;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class ItemDetailViewSmokeTests
{
    [AvaloniaFact]
    public async Task LongTitleKeepsHeaderTextOnOpaqueBackground()
    {
        var entryId = Guid.CreateVersion7();
        using var stub = new StubApi().On("GET", $"/api/library/{entryId}/logs", "[]");
        var title = "Dune: Part Two – Extended Edition Director's Cut Remastered";
        var entry = new LibraryEntryResponse(
            entryId,
            new CatalogItem(CatalogSource.Tmdb, "949", MediaType.Movie, title, 2024, null, ""),
            LibraryStatus.Completed,
            DateTimeOffset.UnixEpoch
        );
        var vm = new ItemDetailViewModel(await stub.LoggedInClientAsync(), entry, () => { });
        var window = new Window
        {
            Width = 320,
            Content = new ItemDetailView { DataContext = vm },
        };

        window.Show();

        var hero = window.GetVisualDescendants().OfType<MediaTrack.Client.Controls.Hero>().Single();
        var opaqueTop = hero.GetVisualDescendants()
            .OfType<Avalonia.Controls.Presenters.ContentPresenter>()
            .First(p => p.Name == "PART_ContentPresenter")
            .TranslatePoint(new Avalonia.Point(0, 0), hero)!
            .Value.Y;
        var eyebrow = hero.GetVisualDescendants()
            .OfType<TextBlock>()
            .Single(t => t.Text == "MOVIE · 2024");
        var eyebrowTop = eyebrow.TranslatePoint(new Avalonia.Point(0, 0), hero)!.Value.Y;
        Assert.True(eyebrowTop >= opaqueTop, $"Eyebrow at {eyebrowTop}, opaque from {opaqueTop}");
    }

    [AvaloniaFact]
    public async Task HeaderShowsCoverTitleAndPills()
    {
        var entryId = Guid.CreateVersion7();
        using var stub = new StubApi().On("GET", $"/api/library/{entryId}/logs", "[]");
        var entry = new LibraryEntryResponse(
            entryId,
            new CatalogItem(CatalogSource.Tmdb, "949", MediaType.Movie, "Heat", 1995, null, ""),
            LibraryStatus.Completed,
            DateTimeOffset.UnixEpoch
        );
        var vm = new ItemDetailViewModel(await stub.LoggedInClientAsync(), entry, () => { });
        await vm.LoadCommand.ExecuteAsync(null);
        var window = new Window
        {
            Width = 390,
            Content = new ItemDetailView { DataContext = vm },
        };

        window.Show();

        var texts = window
            .GetVisualDescendants()
            .OfType<TextBlock>()
            .Where(t => t.IsEffectivelyVisible)
            .Select(t => t.Text)
            .ToList();
        Assert.Contains("MOVIE · 1995", texts);
        Assert.Contains("Heat", texts);
        var hero = window.GetVisualDescendants().OfType<MediaTrack.Client.Controls.Hero>().Single();
        var status = hero.GetVisualDescendants()
            .OfType<ComboBox>()
            .Single(c => AutomationProperties.GetName(c) == "Status");
        var addLog = hero.GetVisualDescendants()
            .OfType<Button>()
            .Single(b => AutomationProperties.GetName(b) == "Add log");
        Assert.Same(status.GetVisualParent(), addLog.GetVisualParent());
    }

    [AvaloniaFact]
    public async Task DetailPageRendersTheReviewAsMarkdown()
    {
        var entryId = Guid.CreateVersion7();
        using var stub = new StubApi().On(
            "GET",
            $"/api/library/{entryId}/logs",
            $$"""
            [{"id":"{{Guid.CreateVersion7()}}","libraryEntryId":"{{entryId}}","startedOn":null,"finishedOn":"2026-11-02",
              "scores":{"story":9},"overallStars":4.5,"review":"**Great**","containsSpoilers":false,
              "updatedAt":"2026-11-02T10:00:00+00:00"}]
            """
        );
        var entry = new LibraryEntryResponse(
            entryId,
            new CatalogItem(CatalogSource.Tmdb, "949", MediaType.Movie, "Heat", 1995, null, ""),
            LibraryStatus.Completed,
            DateTimeOffset.UnixEpoch
        );
        var vm = new ItemDetailViewModel(await stub.LoggedInClientAsync(), entry, () => { });
        await vm.LoadCommand.ExecuteAsync(null);
        var window = new Window { Content = new ItemDetailView { DataContext = vm } };

        window.Show();

        var review = Assert.Single(
            window.GetVisualDescendants().OfType<MarkdownScrollViewer>(),
            m => m.IsVisible
        );
        Assert.Equal("**Great**", review.Markdown);
    }

    [AvaloniaFact]
    public async Task ShowDetailRendersEpisodeCheckboxes()
    {
        var entryId = Guid.CreateVersion7();
        using var stub = new StubApi()
            .On("GET", $"/api/library/{entryId}/logs", "[]")
            .On(
                "GET",
                $"/api/library/{entryId}/seasons",
                """[{"seasonNumber":1,"name":"Season 1","episodeCount":2,"watchedCount":1,"airDate":null}]"""
            )
            .On(
                "GET",
                $"/api/library/{entryId}/seasons/1",
                """
                [{"seasonNumber":1,"episodeNumber":1,"name":"Pilot","airDate":null,"runtime":null,"watchedOn":"2026-11-01","note":null},
                 {"seasonNumber":1,"episodeNumber":2,"name":"Two","airDate":null,"runtime":null,"watchedOn":null,"note":null}]
                """
            );
        var entry = new LibraryEntryResponse(
            entryId,
            new CatalogItem(
                CatalogSource.Tmdb,
                "1399",
                MediaType.TvShow,
                "Thrones",
                2011,
                null,
                ""
            ),
            LibraryStatus.InProgress,
            DateTimeOffset.UnixEpoch
        );
        var vm = new ItemDetailViewModel(await stub.LoggedInClientAsync(), entry, () => { });
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedSeason = vm.Seasons[0];
        await vm.LoadEpisodesCommand.ExecutionTask!;
        var window = new Window { Content = new ItemDetailView { DataContext = vm } };

        window.Show();

        var checkboxes = window
            .GetVisualDescendants()
            .OfType<CheckBox>()
            .Where(c => c.Content is null)
            .ToList();
        Assert.Equal([true, false], checkboxes.Select(c => c.IsChecked == true));
    }
}
