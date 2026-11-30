using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaTrack.Client.Services;

namespace MediaTrack.Client.ViewModels;

public partial class LoginViewModel(ApiClient api, SettingsStore settings, Action onLoggedIn)
    : ViewModelBase
{
    [ObservableProperty]
    public partial string ApiUrl { get; set; } = settings.LoadApiUrl().ToString();

    [ObservableProperty]
    public partial string Email { get; set; } = "";

    [ObservableProperty]
    public partial string Password { get; set; } = "";

    [ObservableProperty]
    public partial string? Error { get; set; }

    [RelayCommand]
    private Task LoginAsync() => RunAsync(LogInAsync);

    [RelayCommand]
    private Task CreateAccountAsync() =>
        RunAsync(async url =>
        {
            await api.RegisterAsync(url, Email, Password);
            await LogInAsync(url);
        });

    private async Task LogInAsync(Uri url)
    {
        await api.LoginAsync(url, Email, Password);
        settings.SaveApiUrl(url);
        onLoggedIn();
    }

    private async Task RunAsync(Func<Uri, Task> action)
    {
        Error = null;
        if (!TryParseApiUrl(out var url))
        {
            Error = "Enter the API address, for example http://localhost:5180.";
            return;
        }

        try
        {
            await action(url);
        }
        catch (ApiException e)
        {
            Error = e.Message;
        }
    }

    private bool TryParseApiUrl(out Uri url)
    {
        var text = ApiUrl.Trim();
        var valid =
            Uri.TryCreate(text.EndsWith('/') ? text : text + "/", UriKind.Absolute, out var parsed)
            && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps);
        url = parsed!;
        return valid;
    }
}
