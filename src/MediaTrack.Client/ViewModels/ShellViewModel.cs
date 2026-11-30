using CommunityToolkit.Mvvm.ComponentModel;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public sealed record Section(string Name, Func<ViewModelBase> CreatePage);

public partial class ShellViewModel : ViewModelBase
{
    private readonly ApiClient _api;

    public ShellViewModel(ApiClient api)
    {
        _api = api;
        Sections =
        [
            new("Home", Home),
            new("Movies", () => Library(MediaType.Movie)),
            new("TV", () => Library(MediaType.TvShow)),
            new("Books", () => Library(MediaType.Book)),
            new("Games", () => Library(MediaType.Game)),
            new("Search", () => new SearchViewModel(api)),
        ];
        SelectedSection = Sections[0];
    }

    public IReadOnlyList<Section> Sections { get; }

    [ObservableProperty]
    public partial Section? SelectedSection { get; set; }

    [ObservableProperty]
    public partial ViewModelBase? CurrentPage { get; set; }

    partial void OnSelectedSectionChanged(Section? value)
    {
        CurrentPage = value?.CreatePage();
        Reload(CurrentPage);
    }

    private HomeViewModel Home()
    {
        HomeViewModel? home = null;
        home = new HomeViewModel(_api, entry => ShowDetail(entry, home!));
        return home;
    }

    private LibraryViewModel Library(MediaType type)
    {
        LibraryViewModel? library = null;
        library = new LibraryViewModel(_api, type, entry => ShowDetail(entry, library!));
        return library;
    }

    private void ShowDetail(LibraryEntryResponse entry, ViewModelBase returnTo)
    {
        var detail = new ItemDetailViewModel(_api, entry, () =>
        {
            CurrentPage = returnTo;
            Reload(returnTo);
        });
        CurrentPage = detail;
        detail.LoadCommand.Execute(null);
    }

    private static void Reload(ViewModelBase? page)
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
