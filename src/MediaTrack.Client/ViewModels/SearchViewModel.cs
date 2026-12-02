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

    public ObservableCollection<SearchResultViewModel> Results { get; } = [];

    [ObservableProperty]
    public partial SearchTypeOption SearchType { get; set; } = SearchTypes[0];

    [ObservableProperty]
    public partial string Query { get; set; } = "";

    public bool IsActive => !string.IsNullOrWhiteSpace(Query) || Results.Count > 0;

    partial void OnQueryChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Results.Clear();
            Error = null;
        }
        OnPropertyChanged(nameof(IsActive));
    }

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

        Error = null;
        Results.Clear();
        try
        {
            foreach (var item in await api.SearchAsync(SearchType.Type, Query.Trim()))
            {
                var result = new SearchResultViewModel(item);
                Results.Add(result);
                result.LoadCoverCommand.Execute(null);
            }
        }
        catch (ApiException e)
        {
            Error = e.Message;
        }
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
