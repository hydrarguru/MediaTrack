using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MediaTrack.Client.ViewModels;

namespace MediaTrack.Client.Views;

public partial class ItemDetailView : UserControl
{
    private readonly HashSet<int> _handledSwipes = [];
    private ItemDetailViewModel? _vm;
    private IInputElement? _focusBeforeSheet;

    public ItemDetailView()
    {
        InitializeComponent();
        AddHandler(InputElement.SwipeGestureEvent, OnSwipe);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null)
        {
            _vm.PropertyChanged -= OnViewModelChanged;
        }
        _vm = DataContext as ItemDetailViewModel;
        if (_vm is not null)
        {
            _vm.PropertyChanged += OnViewModelChanged;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && _vm is { IsAnySheetOpen: true })
        {
            _vm.DismissSheetCommand.Execute(null);
            e.Handled = true;
        }
    }

    // Swiping a log row left is the touch shortcut for Delete; the "…" menu offers the same.
    private void OnSwipe(object? sender, SwipeGestureEventArgs e)
    {
        if (
            e.SwipeDirection == SwipeDirection.Left
            && _handledSwipes.Add(e.Id)
            && e.Source is Control source
            && source.FindAncestorOfType<StackPanel>(includeSelf: true) is { Name: "LogRow" } row
            && row.DataContext is LogEntryViewModel log
        )
        {
            _vm?.RequestDeleteCommand.Execute(log);
            e.Handled = true;
        }
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ItemDetailViewModel.IsAnySheetOpen) || _vm is null)
        {
            return;
        }
        var focus = TopLevel.GetTopLevel(this)?.FocusManager;
        if (_vm.IsAnySheetOpen)
        {
            _focusBeforeSheet = focus?.GetFocusedElement();
            Dispatcher.UIThread.Post(FocusOpenSheet);
        }
        else
        {
            _focusBeforeSheet?.Focus();
            _focusBeforeSheet = null;
        }
    }

    private void FocusOpenSheet()
    {
        var sheet = new Control[] { LogSheet, EpisodeSheet, DeleteSheet }.FirstOrDefault(s =>
            s.IsEffectivelyVisible
        );
        sheet
            ?.GetVisualDescendants()
            .OfType<InputElement>()
            .FirstOrDefault(c => c.Focusable && c.IsEffectivelyEnabled && c.IsEffectivelyVisible)
            ?.Focus(NavigationMethod.Tab);
    }
}
