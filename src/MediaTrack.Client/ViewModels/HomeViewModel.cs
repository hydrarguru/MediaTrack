using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public partial class HomeViewModel(ApiClient api, Action<LibraryEntryResponse>? open = null)
    : ViewModelBase
{
    public ObservableCollection<LibraryItemViewModel> InProgress { get; } = [];
    public ObservableCollection<RecentLogViewModel> RecentLogs { get; } = [];

    [ObservableProperty]
    public partial string? Error { get; set; }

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

        InProgress.Clear();
        foreach (var entry in home.InProgress)
        {
            var item = new LibraryItemViewModel(entry);
            InProgress.Add(item);
            item.LoadCoverCommand.Execute(null);
        }
        RecentLogs.Clear();
        foreach (var recent in home.RecentLogs)
        {
            RecentLogs.Add(new RecentLogViewModel(recent));
        }
    }

    [RelayCommand]
    private void Open(LibraryEntryResponse entry) => open?.Invoke(entry);
}

public sealed class RecentLogViewModel(RecentLogResponse recent)
{
    public LibraryEntryResponse Entry { get; } = recent.Entry;
    public LogEntryResponse Log { get; } = recent.Log;

    public string? ReviewPreview =>
        Log.ContainsSpoilers && Log.Review is not null
            ? "Review hidden: contains spoilers"
            : Log.Review;
}
