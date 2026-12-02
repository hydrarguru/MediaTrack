using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Converters;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public partial class ItemDetailViewModel(ApiClient api, LibraryEntryResponse entry, Action back)
    : ViewModelBase
{
    public override bool ExtendsUnderStatusBar => true;

    public string Eyebrow =>
        (
            Entry.Item.Year is { } year
                ? $"{Labels.For(Entry.Item.Type)} · {year}"
                : Labels.For(Entry.Item.Type)
        ).ToUpperInvariant();

    public static IReadOnlyList<LibraryStatus> Statuses { get; } = Enum.GetValues<LibraryStatus>();

    public LibraryEntryResponse Entry { get; } = entry;

    public ObservableCollection<LogEntryViewModel> Logs { get; } = [];

    public bool IsTvShow => Entry.Item.Type == MediaType.TvShow;

    public ObservableCollection<SeasonViewModel> Seasons { get; } = [];

    public ObservableCollection<EpisodeViewModel> Episodes { get; } = [];

    [ObservableProperty]
    public partial SeasonViewModel? SelectedSeason { get; set; }

    [RelayCommand]
    private async Task LoadEpisodesAsync()
    {
        Episodes.Clear();
        if (SelectedSeason is not { } season)
        {
            return;
        }

        await RunAsync(async () =>
        {
            foreach (
                var episode in await api.GetEpisodesAsync(Entry.Id, season.Season.SeasonNumber)
            )
            {
                Episodes.Add(new EpisodeViewModel(episode));
            }
        });
    }

    [RelayCommand]
    private async Task ToggleEpisodeAsync(EpisodeViewModel episode)
    {
        var watched = episode.IsWatched;
        var saved = await RunAsync(() =>
            watched
                ? MarkAsync(episode)
                : api.UnmarkEpisodeAsync(
                    Entry.Id,
                    episode.Episode.SeasonNumber,
                    episode.Episode.EpisodeNumber
                )
        );
        if (saved)
        {
            AdjustWatchedCount(episode, watched ? 1 : -1);
        }
        else
        {
            episode.IsWatched = !watched;
        }
    }

    [RelayCommand]
    private async Task MarkSeasonWatchedAsync()
    {
        foreach (var episode in Episodes.Where(e => !e.IsWatched).ToList())
        {
            if (!await RunAsync(() => MarkAsync(episode)))
            {
                return;
            }
            episode.IsWatched = true;
            AdjustWatchedCount(episode, 1);
        }
    }

    partial void OnSelectedSeasonChanged(SeasonViewModel? value) =>
        LoadEpisodesCommand.Execute(null);

    private Task MarkAsync(EpisodeViewModel episode) =>
        api.MarkEpisodeAsync(
            Entry.Id,
            episode.Episode.SeasonNumber,
            episode.Episode.EpisodeNumber,
            new MarkEpisodeRequest(
                DateOnly.FromDateTime(DateTime.Today),
                string.IsNullOrWhiteSpace(episode.Note) ? null : episode.Note
            )
        );

    private void AdjustWatchedCount(EpisodeViewModel episode, int change)
    {
        if (
            Seasons.FirstOrDefault(s => s.Season.SeasonNumber == episode.Episode.SeasonNumber) is
            { } season
        )
        {
            season.WatchedCount += change;
        }
    }

    public ObservableCollection<ScoreInputViewModel> ScoreInputs { get; } =
        new(Criteria.For(entry.Item.Type).Select(c => new ScoreInputViewModel(c)));

    [ObservableProperty]
    public partial LibraryStatus Status { get; set; } = entry.Status;

    [ObservableProperty]
    public partial Bitmap? Cover { get; set; }

    [ObservableProperty]
    public partial DateTime? StartedOn { get; set; }

    [ObservableProperty]
    public partial DateTime? FinishedOn { get; set; }

    [ObservableProperty]
    public partial string Review { get; set; } = "";

    [ObservableProperty]
    public partial bool ContainsSpoilers { get; set; }

    [ObservableProperty]
    public partial Guid? EditingLogId { get; set; }

    [ObservableProperty]
    public partial string? Error { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Cover ??= await CoverLoader.LoadAsync(Entry.Item.CoverUrl);
        await RunAsync(ReloadLogsAsync);
        if (IsTvShow)
        {
            await RunAsync(ReloadSeasonsAsync);
        }
    }

    [RelayCommand]
    private async Task SaveStatusAsync() =>
        await RunAsync(() =>
            api.AddAsync(
                new AddToLibraryRequest(
                    Guid.CreateVersion7(),
                    Entry.Item.Source,
                    Entry.Item.ExternalId,
                    Entry.Item.Type,
                    Status
                )
            )
        );

    [RelayCommand]
    private async Task SaveLogAsync() =>
        await RunAsync(async () =>
        {
            var request = new SaveLogEntryRequest(
                ToDate(StartedOn),
                ToDate(FinishedOn),
                ScoreInputs
                    .Where(s => s.Stars is not null)
                    .ToDictionary(s => s.Criterion.Key, s => (int)Math.Round(s.Stars!.Value * 2)),
                Review,
                ContainsSpoilers
            );
            await api.SaveLogAsync(Entry.Id, EditingLogId ?? Guid.CreateVersion7(), request);
            ResetEditor();
            IsLogSheetOpen = false;
            await ReloadLogsAsync();
        });

    [RelayCommand]
    private void EditLog(LogEntryViewModel log)
    {
        IsLogSheetOpen = true;
        EditingLogId = log.Log.Id;
        StartedOn = ToDateTime(log.Log.StartedOn);
        FinishedOn = ToDateTime(log.Log.FinishedOn);
        Review = log.Log.Review ?? "";
        ContainsSpoilers = log.Log.ContainsSpoilers;
        foreach (var input in ScoreInputs)
        {
            input.Stars = log.Log.Scores.TryGetValue(input.Criterion.Key, out var halfStars)
                ? halfStars / 2.0
                : null;
        }
    }

    [RelayCommand]
    private void CancelEdit()
    {
        ResetEditor();
        IsLogSheetOpen = false;
    }

    private async Task DeleteLogAsync(LogEntryViewModel log) =>
        await RunAsync(async () =>
        {
            await api.DeleteLogAsync(Entry.Id, log.Log.Id);
            Logs.Remove(log);
            if (EditingLogId == log.Log.Id)
            {
                ResetEditor();
                IsLogSheetOpen = false;
            }
        });

    [RelayCommand]
    private void Back() => back();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnySheetOpen))]
    public partial bool IsLogSheetOpen { get; private set; }

    public bool IsAnySheetOpen =>
        IsLogSheetOpen || PendingDelete is not null || EditingEpisode is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnySheetOpen))]
    public partial LogEntryViewModel? PendingDelete { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnySheetOpen))]
    public partial EpisodeViewModel? EditingEpisode { get; private set; }

    [ObservableProperty]
    public partial string EpisodeNote { get; set; } = "";

    [ObservableProperty]
    public partial DateTime? EpisodeWatchedOn { get; set; }

    [RelayCommand]
    private void AddLog()
    {
        ResetEditor();
        IsLogSheetOpen = true;
    }

    [RelayCommand]
    private void RequestDelete(LogEntryViewModel log) => PendingDelete = log;

    [RelayCommand]
    private void CancelDelete() => PendingDelete = null;

    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        if (PendingDelete is { } log)
        {
            PendingDelete = null;
            await DeleteLogAsync(log);
        }
    }

    [RelayCommand]
    private void OpenEpisode(EpisodeViewModel episode)
    {
        EpisodeNote = episode.Note;
        EpisodeWatchedOn = ToDateTime(episode.WatchedOn) ?? DateTime.Today;
        EditingEpisode = episode;
    }

    [RelayCommand]
    private void CloseEpisode() => EditingEpisode = null;

    [RelayCommand]
    private void ClearStartedOn() => StartedOn = null;

    [RelayCommand]
    private void ClearFinishedOn() => FinishedOn = null;

    [RelayCommand]
    private void DismissSheet()
    {
        PendingDelete = null;
        EditingEpisode = null;
        if (IsLogSheetOpen)
        {
            CancelEdit();
        }
    }

    [RelayCommand]
    private async Task SaveEpisodeAsync()
    {
        if (EditingEpisode is not { } episode)
        {
            return;
        }
        var watchedOn = DateOnly.FromDateTime(EpisodeWatchedOn ?? DateTime.Today);
        var note = string.IsNullOrWhiteSpace(EpisodeNote) ? null : EpisodeNote;
        var saved = await RunAsync(() =>
            api.MarkEpisodeAsync(
                Entry.Id,
                episode.Episode.SeasonNumber,
                episode.Episode.EpisodeNumber,
                new MarkEpisodeRequest(watchedOn, note)
            )
        );
        if (!saved)
        {
            return;
        }
        episode.Note = note ?? "";
        episode.WatchedOn = watchedOn;
        if (!episode.IsWatched)
        {
            episode.IsWatched = true;
            AdjustWatchedCount(episode, 1);
        }
        EditingEpisode = null;
    }

    partial void OnStatusChanged(LibraryStatus value) => SaveStatusCommand.Execute(null);

    private async Task ReloadLogsAsync()
    {
        var logs = await api.GetLogsAsync(Entry.Id);
        Logs.Clear();
        foreach (var log in logs)
        {
            Logs.Add(new LogEntryViewModel(log, Entry.Item.Type));
        }
    }

    private async Task ReloadSeasonsAsync()
    {
        var seasons = await api.GetSeasonsAsync(Entry.Id);
        Seasons.Clear();
        foreach (var season in seasons)
        {
            Seasons.Add(new SeasonViewModel(season));
        }
    }

    private void ResetEditor()
    {
        EditingLogId = null;
        StartedOn = null;
        FinishedOn = null;
        Review = "";
        ContainsSpoilers = false;
        foreach (var input in ScoreInputs)
        {
            input.Stars = null;
        }
    }

    private async Task<bool> RunAsync(Func<Task> action)
    {
        Error = null;
        try
        {
            await action();
            return true;
        }
        catch (ApiException e)
        {
            Error = e.Message;
            return false;
        }
    }

    private static DateOnly? ToDate(DateTime? value) =>
        value is { } date ? DateOnly.FromDateTime(date) : null;

    private static DateTime? ToDateTime(DateOnly? value) => value?.ToDateTime(TimeOnly.MinValue);
}

public partial class SeasonViewModel(SeasonSummary season) : ViewModelBase
{
    public SeasonSummary Season { get; } = season;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    public partial int WatchedCount { get; set; } = season.WatchedCount;

    public string Label => $"{Season.Name} · {WatchedCount}/{Season.EpisodeCount} watched";
}

public partial class EpisodeViewModel(EpisodeResponse episode) : ViewModelBase
{
    public EpisodeResponse Episode { get; } = episode;

    public string Title => $"{Episode.EpisodeNumber}. {Episode.Name}";

    [ObservableProperty]
    public partial bool IsWatched { get; set; } = episode.WatchedOn is not null;

    [ObservableProperty]
    public partial string Note { get; set; } = episode.Note ?? "";

    [ObservableProperty]
    public partial DateOnly? WatchedOn { get; set; } = episode.WatchedOn;
}

public partial class ScoreInputViewModel(Criterion criterion) : ViewModelBase
{
    public Criterion Criterion { get; } = criterion;

    [ObservableProperty]
    public partial double? Stars { get; set; }

    [RelayCommand]
    private void Clear() => Stars = null;
}

public partial class LogEntryViewModel(LogEntryResponse log, MediaType type) : ViewModelBase
{
    private static readonly CultureInfo Format = CultureInfo.InvariantCulture;

    public LogEntryResponse Log { get; } = log;

    public string Dates =>
        (Log.StartedOn, Log.FinishedOn) switch
        {
            ({ } started, { } finished) => $"{Text(started)} – {Text(finished)}",
            (null, { } finished) => $"Finished {Text(finished)}",
            ({ } started, null) => $"Started {Text(started)}",
            _ => "No dates",
        };

    public string ScoresText =>
        string.Join(
            " · ",
            Criteria
                .For(type)
                .Where(c => Log.Scores.ContainsKey(c.Key))
                .Select(c => $"{c.Label} {Stars(Log.Scores[c.Key] / 2.0)}")
        );

    public string? OverallText => Log.OverallStars is { } stars ? $"★ {Stars(stars)}" : null;

    public bool HasReview => Log.Review is not null;

    public bool IsReviewVisible => HasReview && (!Log.ContainsSpoilers || IsSpoilerRevealed);

    public bool IsSpoilerHidden => HasReview && Log.ContainsSpoilers && !IsSpoilerRevealed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReviewVisible), nameof(IsSpoilerHidden))]
    public partial bool IsSpoilerRevealed { get; set; }

    [RelayCommand]
    private void RevealSpoiler() => IsSpoilerRevealed = true;

    private static string Text(DateOnly date) => date.ToString("d MMM yyyy", Format);

    private static string Stars(double stars) => stars.ToString("0.#", Format);
}
