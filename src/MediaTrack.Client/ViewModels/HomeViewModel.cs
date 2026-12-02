using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Converters;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public partial class HomeViewModel(ApiClient api, Action<LibraryEntryResponse>? open = null)
    : ViewModelBase
{
    public ObservableCollection<LibraryItemViewModel> InProgress { get; } = [];
    public ObservableCollection<RecentLogViewModel> RecentLogs { get; } = [];

    public SearchViewModel Search { get; } = new(api);

    [ObservableProperty]
    public partial string? Error { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExtendsUnderStatusBar))]
    public partial LibraryItemViewModel? Hero { get; private set; }

    public override bool ExtendsUnderStatusBar => false;

    [RelayCommand]
    private async Task LoadAsync()
    {
        Error = null;
        HomeResponse home;
        try
        {
            home = await api.GetHomeAsync();
        }
        catch (ApiException e)
        {
            Error = e.Message;
            return;
        }

        var inProgress = home.InProgress.Select(e => new LibraryItemViewModel(e)).ToList();
        foreach (var item in inProgress)
        {
            item.LoadCoverCommand.Execute(null);
        }
        Hero = inProgress.FirstOrDefault();
        InProgress.Clear();
        foreach (var item in inProgress.Skip(1))
        {
            InProgress.Add(item);
        }
        RecentLogs.Clear();
        foreach (var recent in home.RecentLogs)
        {
            var row = new RecentLogViewModel(recent);
            RecentLogs.Add(row);
            row.LoadCoverCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void Open(LibraryEntryResponse entry) => open?.Invoke(entry);
}

public sealed partial class RecentLogViewModel(RecentLogResponse recent) : ViewModelBase
{
    public LibraryEntryResponse Entry { get; } = recent.Entry;
    public LogEntryResponse Log { get; } = recent.Log;

    public string Meta =>
        string.Join(
            " · ",
            new[]
            {
                Labels.For(Entry.Item.Type),
                Log.OverallStars is { } stars
                    ? string.Create(CultureInfo.InvariantCulture, $"★ {stars:0.0}")
                    : null,
                Log.FinishedOn?.ToString("MMM d", CultureInfo.InvariantCulture),
            }.OfType<string>()
        );

    [ObservableProperty]
    public partial Bitmap? Cover { get; set; }

    [RelayCommand]
    private async Task LoadCoverAsync() => Cover = await CoverLoader.LoadAsync(Entry.Item.CoverUrl);

    public string? ReviewPreview =>
        Log.ContainsSpoilers && Log.Review is not null
            ? "Review hidden: contains spoilers"
            : Log.Review;
}
