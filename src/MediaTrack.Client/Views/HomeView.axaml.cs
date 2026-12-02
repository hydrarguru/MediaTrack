using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MediaTrack.Client.Views;

public partial class HomeView : UserControl
{
    private const double CardSpacing = 12;

    public HomeView() => InitializeComponent();

    private void OnAboutClicked(object? sender, RoutedEventArgs e) => AboutWindow.ShowFor(this);

    private void OnProgressPrevious(object? sender, RoutedEventArgs e) => ScrollProgress(-1);

    private void OnProgressNext(object? sender, RoutedEventArgs e) => ScrollProgress(1);

    private void ScrollProgress(int direction)
    {
        if (this.FindControl<ScrollViewer>("ProgressScroller") is not { } scroller)
        {
            return;
        }
        var cardWidth =
            Application.Current?.TryGetResource("ProgressCardWidth", null, out var value) == true
            && value is double width
                ? width
                : 300;
        var max = Math.Max(0, scroller.Extent.Width - scroller.Viewport.Width);
        var x = Math.Clamp(scroller.Offset.X + direction * (cardWidth + CardSpacing), 0, max);
        scroller.Offset = scroller.Offset.WithX(x);
    }
}
