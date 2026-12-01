using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;

[assembly: AvaloniaTestApplication(typeof(MediaTrack.Client.Tests.HeadlessSetup))]

namespace MediaTrack.Client.Tests;

public static class HeadlessSetup
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

// Mirrors App.axaml without attaching developer tools, which can only happen once per process.
public sealed class TestApp : Application
{
    public override void Initialize()
    {
        Resources.MergedDictionaries.Add(
            new ResourceInclude(new Uri("avares://MediaTrack.Client/"))
            {
                Source = new Uri("/Themes/Tokens.axaml", UriKind.Relative),
            }
        );
        Styles.Add(new FluentTheme());
        DataTemplates.Add(new ViewLocator());
    }
}
