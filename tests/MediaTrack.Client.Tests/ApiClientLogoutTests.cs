using MediaTrack.Client.Services;

namespace MediaTrack.Client.Tests;

public sealed class ApiClientLogoutTests : IDisposable
{
    private readonly StubApi _stub = new();

    public void Dispose() => _stub.Dispose();

    [Fact]
    public async Task RequestsAfterLogOutAreRefusedWithoutHittingTheNetwork()
    {
        var client = await _stub.LoggedInClientAsync();
        client.LogOut();

        await Assert.ThrowsAsync<ApiException>(() =>
            client.GetHomeAsync(TestContext.Current.CancellationToken)
        );

        Assert.DoesNotContain(_stub.Requests, r =>
            r.PathAndQuery.StartsWith("/api/home", StringComparison.Ordinal)
        );
    }
}
