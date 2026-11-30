using System.Net;
using MediaTrack.Client.Services;
using MediaTrack.Client.ViewModels;

namespace MediaTrack.Client.Tests;

public sealed class LoginViewModelTests : IDisposable
{
    private readonly string _settingsDir = Path.Combine(
        Path.GetTempPath(),
        Guid.NewGuid().ToString()
    );
    private readonly StubApi _stub = new();
    private bool _loggedIn;

    private LoginViewModel CreateViewModel() =>
        new(new ApiClient(new HttpClient(_stub)), new SettingsStore(_settingsDir), () =>
            _loggedIn = true
        )
        {
            ApiUrl = "http://192.168.1.20:5180",
            Email = "me@example.com",
            Password = "Secret-1",
        };

    public void Dispose()
    {
        if (Directory.Exists(_settingsDir))
        {
            Directory.Delete(_settingsDir, recursive: true);
        }
    }

    [Fact]
    public async Task SuccessfulLoginRemembersApiUrlAndContinues()
    {
        _stub.WithLogin();
        var vm = CreateViewModel();

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.True(_loggedIn);
        Assert.Null(vm.Error);
        Assert.Equal(
            new Uri("http://192.168.1.20:5180/"),
            new SettingsStore(_settingsDir).LoadApiUrl()
        );
    }

    [Fact]
    public async Task WrongPasswordShowsError()
    {
        _stub.On("POST", "/api/auth/login", "{}", HttpStatusCode.Unauthorized);
        var vm = CreateViewModel();

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.False(_loggedIn);
        Assert.Equal("Wrong email or password, or your session has expired.", vm.Error);
    }

    [Fact]
    public async Task UnreachableApiShowsError()
    {
        _stub.IsUnreachable = true;
        var vm = CreateViewModel();

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.False(_loggedIn);
        Assert.Equal("Can't reach the API at http://192.168.1.20:5180/.", vm.Error);
    }

    [Fact]
    public async Task InvalidApiUrlShowsError()
    {
        var vm = CreateViewModel();
        vm.ApiUrl = "not a url";

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.False(_loggedIn);
        Assert.Equal("Enter the API address, for example http://localhost:5180.", vm.Error);
        Assert.Empty(_stub.Requests);
    }

    [Fact]
    public async Task CreateAccountRegistersThenLogsIn()
    {
        _stub.On("POST", "/api/auth/register", "").WithLogin();
        var vm = CreateViewModel();

        await vm.CreateAccountCommand.ExecuteAsync(null);

        Assert.True(_loggedIn);
        Assert.Equal(
            ["/api/auth/register", "/api/auth/login"],
            _stub.Requests.Select(r => r.PathAndQuery)
        );
    }

    [Fact]
    public async Task ClosedRegistrationShowsTheApiMessage()
    {
        _stub.On(
            "POST",
            "/api/auth/register",
            """{"title":"Registration is closed."}""",
            HttpStatusCode.Forbidden
        );
        var vm = CreateViewModel();

        await vm.CreateAccountCommand.ExecuteAsync(null);

        Assert.False(_loggedIn);
        Assert.Equal("Registration is closed.", vm.Error);
    }
}
