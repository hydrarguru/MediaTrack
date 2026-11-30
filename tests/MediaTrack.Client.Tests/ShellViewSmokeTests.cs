using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;

namespace MediaTrack.Client.Tests;

public sealed class ShellViewSmokeTests
{
    [AvaloniaFact]
    public async Task SidebarShowsTheTmdbLogo()
    {
        using var stub = new StubApi();
        var window = new Window
        {
            Content = new ShellView
            {
                DataContext = new ShellViewModel(await stub.LoggedInClientAsync()),
            },
        };

        window.Show();

        var logo = window.GetVisualDescendants().OfType<Image>().Single(i => i.Name == "TmdbLogo");
        Assert.True(logo.IsEffectivelyVisible);
        Assert.NotNull(logo.Source);
    }
}
