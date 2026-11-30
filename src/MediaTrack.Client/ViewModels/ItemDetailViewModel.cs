using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public partial class ItemDetailViewModel(ApiClient api, LibraryEntryResponse entry, Action back)
    : ViewModelBase
{
    public static IReadOnlyList<LibraryStatus> Statuses { get; } = Enum.GetValues<LibraryStatus>();

    public LibraryEntryResponse Entry { get; } = entry;

    public ObservableCollection<LogEntryViewModel> Logs { get; } = [];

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
    }

    [RelayCommand]
    private Task SaveStatusAsync() =>
        RunAsync(() =>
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
    private Task SaveLogAsync() =>
        RunAsync(async () =>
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
            await ReloadLogsAsync();
        });

    [RelayCommand]
    private void EditLog(LogEntryViewModel log)
    {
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
    private void CancelEdit() => ResetEditor();

    [RelayCommand]
    private Task DeleteLogAsync(LogEntryViewModel log) =>
        RunAsync(async () =>
        {
            await api.DeleteLogAsync(Entry.Id, log.Log.Id);
            Logs.Remove(log);
            if (EditingLogId == log.Log.Id)
            {
                ResetEditor();
            }
        });

    [RelayCommand]
    private void Back() => back();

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

    private async Task RunAsync(Func<Task> action)
    {
        Error = null;
        try
        {
            await action();
        }
        catch (ApiException e)
        {
            Error = e.Message;
        }
    }

    private static DateOnly? ToDate(DateTime? value) =>
        value is { } date ? DateOnly.FromDateTime(date) : null;

    private static DateTime? ToDateTime(DateOnly? value) => value?.ToDateTime(TimeOnly.MinValue);
}

public partial class ScoreInputViewModel(Criterion criterion) : ViewModelBase
{
    public static IReadOnlyList<double?> Options { get; } =
    [
        null,
        .. Enumerable
            .Range(Criteria.MinScore, Criteria.MaxScore)
            .Select(halfStars => (double?)(halfStars / 2.0)),
    ];

    public Criterion Criterion { get; } = criterion;

    [ObservableProperty]
    public partial double? Stars { get; set; }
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
