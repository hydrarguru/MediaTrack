using CommunityToolkit.Mvvm.ComponentModel;
using MediaTrack.Client.Services;

namespace MediaTrack.Client.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private readonly SettingsStore _settings;

    public MainViewModel(ApiClient api, SettingsStore settings)
    {
        _api = api;
        _settings = settings;
        CurrentPage = LoginPage();
    }

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; }

    private void ShowLogin() => CurrentPage = LoginPage();

    private LoginViewModel LoginPage() =>
        new(_api, _settings, () => CurrentPage = new ShellViewModel(_api, ShowLogin));
}
