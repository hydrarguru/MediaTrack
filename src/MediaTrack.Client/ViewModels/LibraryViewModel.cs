using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Converters;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public enum LibrarySort
{
    RecentlyUpdated,
    Title,
}

public partial class LibraryViewModel(
    ApiClient api,
    MediaType type,
    Action<LibraryEntryResponse>? open = null
) : ViewModelBase
{
    private IReadOnlyList<LibraryItemViewModel> _all = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    public partial MediaType Type { get; set; } = type;

    public string Title => ShellViewModel.SidebarItems.First(i => i.LibraryType == Type).Name;

    public static IReadOnlyList<LibraryStatus?> StatusFilters { get; } =
    [null, .. Enum.GetValues<LibraryStatus>().Cast<LibraryStatus?>()];

    public static IReadOnlyList<LibrarySort> Sorts { get; } = Enum.GetValues<LibrarySort>();

    public ObservableCollection<LibraryItemViewModel> Visible { get; } = [];

    [ObservableProperty]
    public partial LibraryStatus? StatusFilter { get; set; }

    [ObservableProperty]
    public partial LibrarySort Sort { get; set; }

    [ObservableProperty]
    public partial string? Error { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Error = null;
        var type = Type;
        List<LibraryItemViewModel> items;
        try
        {
            items = (await api.GetLibraryAsync(type))
                .Select(e => new LibraryItemViewModel(e))
                .ToList();
        }
        catch (ApiException e)
        {
            if (type == Type)
            {
                Error = e.Message;
            }
            return;
        }

        // A load for a type the user already switched away from may finish last.
        if (type != Type)
        {
            return;
        }
        _all = items;
        foreach (var item in _all)
        {
            item.LoadCoverCommand.Execute(null);
        }
        Refresh();
    }

    [RelayCommand]
    private void Open(LibraryItemViewModel item) => open?.Invoke(item.Entry);

    partial void OnTypeChanged(MediaType value) => LoadCommand.Execute(null);

    partial void OnStatusFilterChanged(LibraryStatus? value) => Refresh();

    partial void OnSortChanged(LibrarySort value) => Refresh();

    private void Refresh()
    {
        var matching = _all.Where(i => StatusFilter is null || i.Entry.Status == StatusFilter);
        var sorted =
            Sort == LibrarySort.Title
                ? matching.OrderBy(i => i.Entry.Item.Title, StringComparer.CurrentCultureIgnoreCase)
                : matching.OrderByDescending(i => i.Entry.UpdatedAt);

        Visible.Clear();
        foreach (var item in sorted)
        {
            Visible.Add(item);
        }
    }
}

public partial class LibraryItemViewModel(
    LibraryEntryResponse entry,
    EpisodeProgress? episodeProgress = null
) : ViewModelBase
{
    public LibraryEntryResponse Entry { get; } = entry;

    public string Meta => Entry.Item.Year is { } year ? $"{year} · {Status}" : Status;

    public string AccessibleName =>
        $"{Entry.Item.Title}, {Meta.Replace(" · ", ", ", StringComparison.Ordinal)}";

    public string CardMeta =>
        string.Join(
            " · ",
            new[]
            {
                Labels.For(Entry.Item.Type),
                Entry.Item.Year?.ToString(CultureInfo.InvariantCulture),
                Status,
            }.OfType<string>()
        );

    public string ProgressText =>
        Entry.Item.Type != MediaType.TvShow
            ? $"Updated {Entry.UpdatedAt.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture)}"
        : episodeProgress is null ? "No episodes watched yet"
        : string.Create(
            CultureInfo.InvariantCulture,
            $"{episodeProgress.WatchedCount} {(episodeProgress.WatchedCount == 1 ? "episode" : "episodes")} watched · last S{episodeProgress.LastSeason}E{episodeProgress.LastEpisode}"
        );

    private string Status => Labels.For(Entry.Status);

    [ObservableProperty]
    public partial Bitmap? Cover { get; set; }

    [RelayCommand]
    private async Task LoadCoverAsync() => Cover = await CoverLoader.LoadAsync(Entry.Item.CoverUrl);
}
