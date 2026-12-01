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
        Resources.MergedDictionaries.Add(Resource("Tokens"));
        Resources.MergedDictionaries.Add(Resource("Icons"));
        Styles.Add(new FluentTheme());
        Styles.Add(Style("Controls"));
        DataTemplates.Add(new ViewLocator());
    }

    private static readonly Uri Base = new("avares://MediaTrack.Client/");

    private static ResourceInclude Resource(string name) =>
        new(Base) { Source = new Uri($"/Themes/{name}.axaml", UriKind.Relative) };

    private static StyleInclude Style(string name) =>
        new(Base) { Source = new Uri($"/Themes/{name}.axaml", UriKind.Relative) };
}
