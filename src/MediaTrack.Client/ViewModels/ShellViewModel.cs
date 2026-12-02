using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public enum Destination
{
    Home,
    Library,
    Search,
}

public sealed record SidebarItem(
    string Name,
    Destination Destination,
    MediaType? LibraryType,
    string IconKey
);

public partial class ShellViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private readonly Action _onLoggedOut;
    private readonly LibraryViewModel _library;
    private readonly Dictionary<Destination, Navigator> _navigators;

    public ShellViewModel(ApiClient api, Action onLoggedOut)
    {
        _api = api;
        _onLoggedOut = onLoggedOut;
        Connection = new ConnectionStatusViewModel(api, TimeSpan.FromSeconds(30));
        _library = new LibraryViewModel(api, MediaType.Movie, OpenFromLibrary);
        _navigators = new()
        {
            [Destination.Home] = new Navigator(new HomeViewModel(api, OpenFromHome)),
            [Destination.Library] = new Navigator(_library),
            [Destination.Search] = new Navigator(new SearchViewModel(api)),
        };
        foreach (var navigator in _navigators.Values)
        {
            Watch(navigator.Current);
            navigator.PropertyChanged += (sender, _) =>
            {
                if (sender == Navigator)
                {
                    PageChanged();
                }
            };
        }
        Reload(CurrentPage);
    }

    public static IReadOnlyList<SidebarItem> SidebarItems { get; } =
    [
        new("Home", Destination.Home, null, "Home"),
        new("Search", Destination.Search, null, "Search"),
        new("Movies", Destination.Library, MediaType.Movie, "Movie"),
        new("TV", Destination.Library, MediaType.TvShow, "Tv"),
        new("Books", Destination.Library, MediaType.Book, "Book"),
        new("Games", Destination.Library, MediaType.Game, "Game"),
    ];

    public static IReadOnlyList<SidebarItem> LibraryTypes { get; } =
    [.. SidebarItems.Where(i => i.LibraryType is not null)];

    public static IReadOnlyList<SidebarItem> PageItems { get; } =
    [.. SidebarItems.Where(i => i.LibraryType is null)];

    public SidebarItem? SelectedPageItem
    {
        get => PageItems.Contains(SelectedSidebarItem) ? SelectedSidebarItem : null;
        set => SelectedSidebarItem = value;
    }

    public SidebarItem? SelectedLibraryItem
    {
        get => LibraryTypes.Contains(SelectedSidebarItem) ? SelectedSidebarItem : null;
        set => SelectedSidebarItem = value;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(SelectedSidebarItem),
        nameof(SelectedPageItem),
        nameof(SelectedLibraryItem)
    )]
    public partial Destination SelectedDestination { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(SelectedSidebarItem),
        nameof(SelectedPageItem),
        nameof(SelectedLibraryItem)
    )]
    public partial MediaType LibraryType { get; set; } = MediaType.Movie;

    public SidebarItem? SelectedSidebarItem
    {
        get =>
            SidebarItems.First(i =>
                i.Destination == SelectedDestination
                && (i.LibraryType is null || i.LibraryType == LibraryType)
            );
        set
        {
            if (value is null)
            {
                return;
            }
            if (value.LibraryType is { } type && type != LibraryType)
            {
                LibraryType = type;
                _navigators[Destination.Library].PopToRoot();
            }
            SelectedDestination = value.Destination;
        }
    }

    public ConnectionStatusViewModel Connection { get; }

    public ViewModelBase CurrentPage => Navigator.Current;

    public bool CanGoBack => Navigator.CanGoBack;

    // Mirror ScreenMarginCompact, ScreenMarginWide, TabBarClearance and TabBarMargin in Tokens.axaml.
    private const double CompactMargin = 16;
    private const double WideMargin = 20;
    private const double TabBarClearance = 86;
    private const double TabBarOffset = 16;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageMargin), nameof(ScrollPadding), nameof(ShowsTabBar))]
    public partial bool IsCompact { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(PageMargin),
        nameof(ScrollPadding),
        nameof(SheetInset),
        nameof(SidebarMargin),
        nameof(TabBarMargin),
        nameof(NavigationBarMargin)
    )]
    public partial Thickness SafeArea { get; set; }

    public Thickness PageMargin
    {
        get
        {
            var bleeds = CurrentPage.ExtendsUnderStatusBar;
            var side = IsCompact ? CompactMargin : WideMargin;
            var inset = bleeds ? 0 : side;
            var top = bleeds ? 0 : side + SafeArea.Top;
            // On wide windows the sidebar already sits in the left inset.
            var left = IsCompact ? inset + SafeArea.Left : inset;
            var bottom = IsCompact ? 0 : WideMargin + SafeArea.Bottom;
            return new Thickness(left, top, inset + SafeArea.Right, bottom);
        }
    }

    // Content scrolls under the pill, so the clearance is padding inside each page's scroller.
    public Thickness ScrollPadding =>
        IsCompact ? new Thickness(0, 0, 0, TabBarClearance + SafeArea.Bottom) : default;

    public Thickness SheetInset => new(0, SafeArea.Top, 0, SafeArea.Bottom);

    public Thickness SidebarMargin => new(SafeArea.Left, SafeArea.Top, 0, SafeArea.Bottom);

    // Hidden while a sheet is open so neither can take taps meant for the sheet.
    public bool ShowsTabBar => IsCompact && !IsSheetOpen;

    public bool ShowsNavigationBar => CanGoBack && !IsSheetOpen;

    private bool IsSheetOpen => CurrentPage is ItemDetailViewModel { IsAnySheetOpen: true };

    public Thickness TabBarMargin => new(0, 0, 0, TabBarOffset + SafeArea.Bottom);

    public Thickness NavigationBarMargin => new(SafeArea.Left, SafeArea.Top, 0, 0);

    private Navigator Navigator => _navigators[SelectedDestination];

    [RelayCommand]
    public void Select(Destination destination)
    {
        if (destination == SelectedDestination)
        {
            Navigator.PopToRoot();
        }
        else
        {
            SelectedDestination = destination;
        }
    }

    [RelayCommand]
    private void LogOut()
    {
        Connection.Stop();
        _api.LogOut();
        _onLoggedOut();
    }

    private bool CanLeavePage =>
        CanGoBack && CurrentPage is not ItemDetailViewModel { IsAnySheetOpen: true };

    [RelayCommand(CanExecute = nameof(CanLeavePage))]
    private void Back()
    {
        if (!CanLeavePage)
        {
            return;
        }
        Navigator.Pop();
        Reload(CurrentPage);
    }

    partial void OnSelectedDestinationChanged(Destination value)
    {
        PageChanged();
        Reload(CurrentPage);
    }

    partial void OnLibraryTypeChanged(MediaType value) => _library.Type = value;

    private void Watch(ViewModelBase page) =>
        page.PropertyChanged += (_, e) =>
        {
            if (
                e.PropertyName == nameof(ViewModelBase.ExtendsUnderStatusBar)
                && page == CurrentPage
            )
            {
                OnPropertyChanged(nameof(PageMargin));
            }
        };

    private void PageChanged()
    {
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(PageMargin));
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(ShowsTabBar));
        OnPropertyChanged(nameof(ShowsNavigationBar));
        BackCommand.NotifyCanExecuteChanged();
    }

    private void OpenFromHome(LibraryEntryResponse entry) =>
        ShowDetail(entry, _navigators[Destination.Home]);

    private void OpenFromLibrary(LibraryEntryResponse entry) =>
        ShowDetail(entry, _navigators[Destination.Library]);

    private void ShowDetail(LibraryEntryResponse entry, Navigator navigator)
    {
        var detail = new ItemDetailViewModel(_api, entry, () =>
        {
            navigator.Pop();
            Reload(navigator.Current);
        });
        detail.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ItemDetailViewModel.IsAnySheetOpen))
            {
                BackCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(ShowsTabBar));
                OnPropertyChanged(nameof(ShowsNavigationBar));
            }
        };
        Watch(detail);
        navigator.Push(detail);
        detail.LoadCommand.Execute(null);
    }

    private static void Reload(ViewModelBase page)
    {
        switch (page)
        {
            case HomeViewModel home:
                home.LoadCommand.Execute(null);
                break;
            case LibraryViewModel library:
                library.LoadCommand.Execute(null);
                break;
        }
    }
}
