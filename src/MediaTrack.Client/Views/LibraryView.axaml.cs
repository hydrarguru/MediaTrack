using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace MediaTrack.Client.Views;

public partial class LibraryView : UserControl
{
    private const double MinCardWidth = 160;

    public LibraryView() => InitializeComponent();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (Grid.ItemsPanelRoot is UniformGrid grid)
        {
            grid.Columns = Math.Max(2, (int)(e.NewSize.Width / MinCardWidth));
        }
    }
}
