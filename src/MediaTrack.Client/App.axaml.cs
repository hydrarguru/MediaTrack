using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MediaTrack.Client.Services;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;

namespace MediaTrack.Client;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
#if DEBUG
        this.AttachDeveloperTools();
#endif
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var api = new ApiClient(new HttpClient { Timeout = TimeSpan.FromSeconds(30) });
        var settings = SettingsStore.ForCurrentUser();
        MainViewModel CreateMainViewModel() => new(api, settings);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = CreateMainViewModel() };
        }
        else if (
            ApplicationLifetime is IActivityApplicationLifetime singleViewFactoryApplicationLifetime
        )
        {
            singleViewFactoryApplicationLifetime.MainViewFactory = () =>
                new MainView { DataContext = CreateMainViewModel() };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView { DataContext = CreateMainViewModel() };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
