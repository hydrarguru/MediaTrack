using Avalonia.Controls;
using MediaTrack.Client.ViewModels;

namespace MediaTrack.Client.Views;

public partial class ShellView : UserControl
{
    public ShellView() => InitializeComponent();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (
            DataContext is ShellViewModel vm
            && this.TryFindResource("CompactBreakpoint", out var breakpoint)
        )
        {
            vm.IsCompact = e.NewSize.Width < (double)breakpoint!;
        }
    }
}
