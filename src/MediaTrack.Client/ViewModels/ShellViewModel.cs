using CommunityToolkit.Mvvm.ComponentModel;
using MediaTrack.Client.Services;
using MediaTrack.Contracts;

namespace MediaTrack.Client.ViewModels;

public sealed record Section(string Name, Func<ViewModelBase> CreatePage);

public partial class ShellViewModel : ViewModelBase
{
    public ShellViewModel(ApiClient api)
    {
        Sections =
        [
            new("Home", () => ComingSoon("Your in-progress items and recent log entries")),
            new("Movies", () => new LibraryViewModel(api, MediaType.Movie)),
            new("TV", () => ComingSoon("TV tracking")),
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

    private static PlaceholderViewModel ComingSoon(string feature) =>
        new($"{feature}: coming soon.");
}

public sealed class PlaceholderViewModel(string message) : ViewModelBase
{
    public string Message { get; } = message;
}
