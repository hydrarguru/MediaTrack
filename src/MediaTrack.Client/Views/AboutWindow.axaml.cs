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
        var about = new AboutWindow();
        if (TopLevel.GetTopLevel(anchor) is Window owner)
        {
            about.Show(owner);
        }
        else
        {
            about.Show();
        }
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
