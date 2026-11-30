using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace MediaTrack.Client.Android;

// Debug builds talk to the development API over plain HTTP on the local network.
#if DEBUG
[Application(UsesCleartextTraffic = true)]
#else
[Application]
#endif
public class Application : AvaloniaAndroidApplication<App>
{
    protected Application(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer) { }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).WithInterFont();
}
