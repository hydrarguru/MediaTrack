using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Interactivity;
using MediaTrack.Client.ViewModels;

namespace MediaTrack.Client.Views;

public partial class ShellView : UserControl
{
    private IInsetsManager? _insets;
    private bool _isAttached;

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

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        StartConnectionPolling();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        StartConnectionPolling();

        _insets = TopLevel.GetTopLevel(this)?.InsetsManager;
        if (_insets is null)
        {
            return;
        }
        _insets.DisplayEdgeToEdgePreference = true;
        _insets.SafeAreaChanged += OnSafeAreaChanged;
        ApplySafeArea(_insets.SafeAreaPadding);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _isAttached = false;
        if (DataContext is ShellViewModel vm)
        {
            vm.Connection.Stop();
        }
        if (_insets is not null)
        {
            _insets.SafeAreaChanged -= OnSafeAreaChanged;
            _insets = null;
        }
    }

    private void OnAboutClicked(object? sender, RoutedEventArgs e) => AboutWindow.ShowFor(this);

    private void StartConnectionPolling()
    {
        if (_isAttached && DataContext is ShellViewModel vm)
        {
            vm.Connection.Start();
        }
    }

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) =>
        ApplySafeArea(e.SafeAreaPadding);

    private void ApplySafeArea(Thickness padding)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.SafeArea = padding;
        }
    }
}
