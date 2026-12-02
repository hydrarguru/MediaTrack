using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace MediaTrack.Client.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        VersionText.Text = $"Version {Version}";
    }

    public static void ShowFor(Visual anchor)
    {
        if (TopLevel.GetTopLevel(anchor) is not Window owner)
        {
            new AboutWindow().Show();
            return;
        }
        if (owner.OwnedWindows.FirstOrDefault(window => window is AboutWindow) is AboutWindow about)
        {
            about.Activate();
            return;
        }
        new AboutWindow().Show(owner);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    private static string Version =>
        typeof(AboutWindow).Assembly.GetName().Version is { } version
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : "—";
}
