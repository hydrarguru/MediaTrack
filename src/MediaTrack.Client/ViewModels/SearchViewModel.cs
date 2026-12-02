using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public partial class SearchViewModel(ApiClient api) : ViewModelBase
{
    public static IReadOnlyList<LibraryStatus> Statuses { get; } = Enum.GetValues<LibraryStatus>();

    public static IReadOnlyList<SearchTypeOption> SearchTypes { get; } =
    [
        new(MediaType.Movie, "Movies"),
        new(MediaType.TvShow, "TV"),
        new(MediaType.Book, "Books"),
        new(MediaType.Game, "Games"),
    ];

    private int _searchGeneration;

    public ObservableCollection<SearchResultViewModel> Results { get; } = [];

    [ObservableProperty]
    public partial SearchTypeOption SearchType { get; set; } = SearchTypes[0];

    [ObservableProperty]
    public partial string Query { get; set; } = "";

    [ObservableProperty]
    public partial bool IsSearching { get; private set; }

    [ObservableProperty]
    public partial bool HasSearched { get; private set; }

    public bool IsActive => !string.IsNullOrWhiteSpace(Query) || Results.Count > 0;

    partial void OnQueryChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Clear();
        }
        OnPropertyChanged(nameof(IsActive));
    }

    partial void OnSearchTypeChanged(SearchTypeOption value) => Clear();

    [ObservableProperty]
    public partial LibraryStatus AddAs { get; set; } = LibraryStatus.Planned;

    [ObservableProperty]
    public partial string? Error { get; set; }

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(Query))
        {
            return;
        }

        var generation = ++_searchGeneration;
        Error = null;
        Results.Clear();
        HasSearched = false;
        IsSearching = true;
        CatalogItem[] found;
        try
        {
            found = await api.SearchAsync(SearchType.Type, Query.Trim());
        }
        catch (ApiException e)
        {
            if (generation != _searchGeneration)
            {
                return;
            }
            IsSearching = false;
            Error = e.Message;
            return;
        }

        if (generation != _searchGeneration)
        {
            return;
        }
        foreach (var item in found)
        {
            var result = new SearchResultViewModel(item);
            Results.Add(result);
            result.LoadCoverCommand.Execute(null);
        }
        HasSearched = true;
        IsSearching = false;
    }

    private void Clear()
    {
        _searchGeneration++;
        Results.Clear();
        Error = null;
        IsSearching = false;
        HasSearched = false;
        OnPropertyChanged(nameof(IsActive));
    }

    [RelayCommand]
    private async Task AddAsync(SearchResultViewModel result)
    {
        Error = null;
        var item = result.Item;
        try
        {
            await api.AddAsync(
                new AddToLibraryRequest(
                    Guid.CreateVersion7(),
                    item.Source,
                    item.ExternalId,
                    item.Type,
                    AddAs
                )
            );
            result.IsAdded = true;
        }
        catch (ApiException e)
        {
            Error = e.Message;
        }
    }
}

public sealed record SearchTypeOption(MediaType Type, string Label);

public partial class SearchResultViewModel(CatalogItem item) : ViewModelBase
{
    public CatalogItem Item { get; } = item;

    public Uri? InfoUrl =>
        Item.Source == CatalogSource.GoogleBooks
            ? new Uri($"https://books.google.com/books?id={Uri.EscapeDataString(Item.ExternalId)}")
            : null;

    public string? Byline => Item.Creator is null ? null : $"by {Item.Creator}";

    [ObservableProperty]
    public partial bool IsAdded { get; set; }

    [ObservableProperty]
    public partial Bitmap? Cover { get; set; }

    [RelayCommand]
    private async Task LoadCoverAsync() => Cover = await CoverLoader.LoadAsync(Item.CoverUrl);
}
