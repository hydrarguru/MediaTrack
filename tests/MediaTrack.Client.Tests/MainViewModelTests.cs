using MediaTrack.Client.Services;
using MediaTrack.Client.ViewModels;

namespace MediaTrack.Client.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private const string ApiUrl = "http://192.168.1.20:5180";

    private readonly string _settingsDir = Path.Combine(
        Path.GetTempPath(),
        Guid.NewGuid().ToString()
    );
    private readonly StubApi _stub = new StubApi().WithLogin();

    public void Dispose()
    {
        _stub.Dispose();
        if (Directory.Exists(_settingsDir))
        {
            Directory.Delete(_settingsDir, recursive: true);
        }
    }

    [Fact]
    public async Task LogOutReturnsToLoginWithBlankCredentialsAndRememberedAddress()
    {
        var vm = CreateViewModel();
        await LogInAsync(vm);
        var shell = Assert.IsType<ShellViewModel>(vm.CurrentPage);
        Assert.IsType<HomeViewModel>(shell.CurrentPage);

        shell.LogOutCommand.Execute(null);

        var login = Assert.IsType<LoginViewModel>(vm.CurrentPage);
        Assert.Equal("", login.Email);
        Assert.Equal("", login.Password);
        Assert.Equal("http://192.168.1.20:5180/", login.ApiUrl);
    }

    [Fact]
    public async Task CanLogInAgainAfterLogOut()
    {
        var vm = CreateViewModel();
        await LogInAsync(vm);
        var shell = Assert.IsType<ShellViewModel>(vm.CurrentPage);
        shell.LogOutCommand.Execute(null);

        await LogInAsync(vm);

        Assert.IsType<ShellViewModel>(vm.CurrentPage);
    }

    private MainViewModel CreateViewModel() =>
        new(new ApiClient(new HttpClient(_stub)), new SettingsStore(_settingsDir));

    private static async Task LogInAsync(MainViewModel vm)
    {
        var login = Assert.IsType<LoginViewModel>(vm.CurrentPage);
        login.ApiUrl = ApiUrl;
        login.Email = "me@example.com";
        login.Password = "Secret-1";
        await login.LoginCommand.ExecuteAsync(null);
        Assert.Null(login.Error);
    }
}
