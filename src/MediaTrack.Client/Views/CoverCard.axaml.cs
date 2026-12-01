using Avalonia.Controls;

namespace MediaTrack.Client.Views;

public partial class CoverCard : UserControl
{
    public CoverCard() => InitializeComponent();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        CoverFrame.Height = e.NewSize.Width * 1.5;
    }
}
