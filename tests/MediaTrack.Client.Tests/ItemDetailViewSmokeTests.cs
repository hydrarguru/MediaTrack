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
}
