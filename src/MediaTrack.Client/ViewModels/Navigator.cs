using CommunityToolkit.Mvvm.ComponentModel;

namespace MediaTrack.Client.ViewModels;

public sealed class Navigator(ViewModelBase root) : ObservableObject
{
    private readonly List<ViewModelBase> _pages = [root];

    public ViewModelBase Current => _pages[^1];

    public bool CanGoBack => _pages.Count > 1;

    public void Push(ViewModelBase page)
    {
        _pages.Add(page);
        Changed();
    }

    public void Pop()
    {
        if (CanGoBack)
        {
            _pages.RemoveAt(_pages.Count - 1);
            Changed();
        }
    }

    public void PopToRoot()
    {
        if (CanGoBack)
        {
            _pages.RemoveRange(1, _pages.Count - 1);
            Changed();
        }
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(CanGoBack));
    }
}
