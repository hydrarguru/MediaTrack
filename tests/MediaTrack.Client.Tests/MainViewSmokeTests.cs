using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MediaTrack.Client.Services;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;

namespace MediaTrack.Client.Tests;

public sealed class MainViewSmokeTests
{
    [AvaloniaFact]
    public void AppStartsOnTheLoginScreen()
    {
        var settings = new SettingsStore(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())
        );
        var window = new Window
        {
            Content = new MainView
            {
                DataContext = new MainViewModel(new ApiClient(new HttpClient()), settings),
            },
        };

        window.Show();

        var apiUrl = window
            .GetVisualDescendants()
            .OfType<TextBox>()
            .Single(t => t.Name == "ApiUrl");
        Assert.Equal("http://localhost:5180/", apiUrl.Text);
    }
}
