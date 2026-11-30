using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(MediaTrack.Client.Tests.HeadlessSetup))]

namespace MediaTrack.Client.Tests;

public static class HeadlessSetup
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
