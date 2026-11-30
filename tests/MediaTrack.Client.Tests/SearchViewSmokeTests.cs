using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class SearchViewSmokeTests
{
    [AvaloniaFact]
    public async Task BookResultsShowTheGoogleBooksLinkAndAttribution()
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

        var visible = window
            .GetVisualDescendants()
            .OfType<Control>()
            .Where(c => c.IsEffectivelyVisible)
            .ToList();
        var link = Assert.Single(visible.OfType<HyperlinkButton>());
        Assert.Equal(new Uri("https://books.google.com/books?id=dune1"), link.NavigateUri);
        Assert.NotNull(
            Assert.Single(visible.OfType<Image>(), i => i.Name == "PoweredByGoogle").Source
        );
        Assert.Contains(visible.OfType<TextBlock>(), t => t.Text == "by Frank Herbert");
    }
}
