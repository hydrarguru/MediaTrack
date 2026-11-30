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
            new("Home", () => ComingSoon("Your in-progress items and recent log entries")),
            new("Movies", () => Library(MediaType.Movie)),
            new("TV", () => Library(MediaType.TvShow)),
            new("Books", () => ComingSoon("Book tracking")),
            new("Games", () => ComingSoon("Game tracking")),
            new("Search", () => new SearchViewModel(api)),
        ];
        SelectedSection = Sections[1];
    }

    public IReadOnlyList<Section> Sections { get; }

    [ObservableProperty]
    public partial Section? SelectedSection { get; set; }

    [ObservableProperty]
    public partial ViewModelBase? CurrentPage { get; set; }

    partial void OnSelectedSectionChanged(Section? value)
    {
        CurrentPage = value?.CreatePage();
        if (CurrentPage is LibraryViewModel library)
        {
            library.LoadCommand.Execute(null);
        }
    }

    private LibraryViewModel Library(MediaType type)
    {
        LibraryViewModel? library = null;
        library = new LibraryViewModel(_api, type, entry => ShowDetail(entry, library!));
        return library;
    }

    private void ShowDetail(LibraryEntryResponse entry, LibraryViewModel library)
    {
        var detail = new ItemDetailViewModel(_api, entry, () =>
        {
            CurrentPage = library;
            library.LoadCommand.Execute(null);
        });
        CurrentPage = detail;
        detail.LoadCommand.Execute(null);
    }

    private static PlaceholderViewModel ComingSoon(string feature) =>
        new($"{feature}: coming soon.");
}

public sealed class PlaceholderViewModel(string message) : ViewModelBase
{
    public string Message { get; } = message;
}
