using System.Net;
using MediaTrack.Client.Services;
using MediaTrack.Client.ViewModels;

namespace MediaTrack.Client.Tests;

public sealed class ConnectionStatusViewModelTests : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly StubApi _stub = new();

    private async Task<ConnectionStatusViewModel> CreateAsync()
    {
        var vm = new ConnectionStatusViewModel(await _stub.LoggedInClientAsync(), Interval);
        return vm;
    }

    public void Dispose() => _stub.Dispose();

    [Fact]
    public async Task StartsChecking()
    {
        var vm = await CreateAsync();

        Assert.Equal(ConnectionState.Checking, vm.State);
        Assert.Equal("Checking…", vm.Label);
    }

    [Fact]
    public async Task DetailsListServerStatusAndLastCheck()
    {
        _stub.On("GET", "/health", "Healthy");
        var vm = await CreateAsync();
        Assert.DoesNotContain("Last checked", vm.Details);

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Contains("Server: http://", vm.Details);
        Assert.Contains("Status: Connected", vm.Details);
        Assert.Contains("Last checked: ", vm.Details);
    }

    [Fact]
    public async Task HealthyApiIsConnected()
    {
        _stub.On("GET", "/health", "Healthy");
        var vm = await CreateAsync();

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(ConnectionState.Connected, vm.State);
        Assert.Equal("Connected", vm.Label);
    }

    [Fact]
    public async Task UnreachableApiIsUnavailable()
    {
        var vm = await CreateAsync();
        _stub.IsUnreachable = true;

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(ConnectionState.Unreachable, vm.State);
        Assert.Equal("API unavailable", vm.Label);
    }

    [Fact]
    public async Task UnhealthyDatabaseIsUnavailable()
    {
        _stub.On("GET", "/health", "Unhealthy", HttpStatusCode.ServiceUnavailable);
        var vm = await CreateAsync();

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(ConnectionState.Unreachable, vm.State);
    }

    [Fact]
    public async Task RecoversWhenApiReturns()
    {
        var vm = await CreateAsync();
        _stub.IsUnreachable = true;
        await vm.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(ConnectionState.Unreachable, vm.State);

        _stub.IsUnreachable = false;
        _stub.On("GET", "/health", "Healthy");
        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(ConnectionState.Connected, vm.State);
    }

    [Fact]
    public async Task TimeoutIsUnavailableInsteadOfStoppingTheWatch()
    {
        _stub.On("GET", "/health", "Healthy");
        var vm = await CreateAsync();
        _stub.FailureOnce = new TaskCanceledException();

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(ConnectionState.Unreachable, vm.State);
    }

    [Fact]
    public async Task PollingRecoversAfterATimeout()
    {
        _stub.On("GET", "/health", "Healthy");
        var vm = new ConnectionStatusViewModel(
            await _stub.LoggedInClientAsync(),
            TimeSpan.FromMilliseconds(10)
        );
        _stub.FailureOnce = new TaskCanceledException();

        try
        {
            vm.Start();
            var deadline = DateTime.UtcNow.AddSeconds(2);
            while (vm.State != ConnectionState.Connected && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10, TestContext.Current.CancellationToken);
            }
        }
        finally
        {
            vm.Stop();
        }

        Assert.Equal(ConnectionState.Connected, vm.State);
    }

    [Fact]
    public async Task StartPollsRepeatedly()
    {
        _stub.On("GET", "/health", "Healthy");
        var vm = new ConnectionStatusViewModel(
            await _stub.LoggedInClientAsync(),
            TimeSpan.FromMilliseconds(10)
        );

        try
        {
            vm.Start();
            var deadline = DateTime.UtcNow.AddSeconds(2);
            while (HealthRequests() < 2 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10, TestContext.Current.CancellationToken);
            }
        }
        finally
        {
            vm.Stop();
        }

        Assert.True(HealthRequests() >= 2, $"Only {HealthRequests()} health checks");
    }

    [Fact]
    public async Task StopEndsPolling()
    {
        _stub.On("GET", "/health", "Healthy");
        var vm = new ConnectionStatusViewModel(
            await _stub.LoggedInClientAsync(),
            TimeSpan.FromMilliseconds(10)
        );

        vm.Start();
        vm.Stop();
        var afterStop = HealthRequests();
        await Task.Delay(100, TestContext.Current.CancellationToken);

        Assert.Equal(afterStop, HealthRequests());
    }

    private int HealthRequests() =>
        _stub.Requests.Count(r => r.Method == HttpMethod.Get && r.PathAndQuery == "/health");
}
