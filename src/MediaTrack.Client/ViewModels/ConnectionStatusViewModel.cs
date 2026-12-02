using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Services;

namespace MediaTrack.Client.ViewModels;

public enum ConnectionState
{
    Checking,
    Connected,
    Unreachable,
}

public partial class ConnectionStatusViewModel(ApiClient api, TimeSpan interval)
    : ViewModelBase,
        IDisposable
{
    private CancellationTokenSource? _polling;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(Label),
        nameof(IsConnected),
        nameof(IsUnreachable),
        nameof(Details)
    )]
    public partial ConnectionState State { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details))]
    public partial DateTimeOffset? LastChecked { get; private set; }

    public string Details =>
        string.Join(
            Environment.NewLine,
            new[]
            {
                $"Server: {api.BaseUrl}",
                $"Status: {Label}",
                LastChecked?.ToLocalTime().ToString("T", CultureInfo.CurrentCulture) is { } time
                    ? $"Last checked: {time}"
                    : null,
            }.OfType<string>()
        );

    public bool IsConnected => State == ConnectionState.Connected;

    public bool IsUnreachable => State == ConnectionState.Unreachable;

    public string Label =>
        State switch
        {
            ConnectionState.Connected => "Connected",
            ConnectionState.Unreachable => "API unavailable",
            _ => "Checking…",
        };

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        State = await api.CheckHealthAsync(cancellationToken)
            ? ConnectionState.Connected
            : ConnectionState.Unreachable;
        LastChecked = DateTimeOffset.Now;
    }

    public void Start()
    {
        if (_polling is not null)
        {
            return;
        }
        _polling = new CancellationTokenSource();
        _ = PollAsync(_polling.Token);
    }

    public void Dispose()
    {
        Stop();
        GC.SuppressFinalize(this);
    }

    public void Stop()
    {
        _polling?.Cancel();
        _polling = null;
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(interval);
        try
        {
            await RefreshAsync(cancellationToken);
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await RefreshAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) { }
    }
}
