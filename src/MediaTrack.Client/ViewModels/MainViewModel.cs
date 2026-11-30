using CommunityToolkit.Mvvm.ComponentModel;
using MediaTrack.Client.Services;

namespace MediaTrack.Client.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public MainViewModel(ApiClient api, SettingsStore settings) =>
        CurrentPage = new LoginViewModel(api, settings, () =>
            CurrentPage = new ShellViewModel(api)
        );

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; }
}
