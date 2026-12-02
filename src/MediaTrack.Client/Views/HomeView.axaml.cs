using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MediaTrack.Client.Views;

public partial class HomeView : UserControl
{
    public HomeView() => InitializeComponent();

    private void OnAboutClicked(object? sender, RoutedEventArgs e) => AboutWindow.ShowFor(this);
}
