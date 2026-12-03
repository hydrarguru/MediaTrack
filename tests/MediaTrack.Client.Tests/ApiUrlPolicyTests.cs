using MediaTrack.Client.Services;

namespace MediaTrack.Client.Tests;

public sealed class ApiUrlPolicyTests
{
    [Theory]
    [InlineData("https://example.com/")]
    [InlineData("http://localhost:5180/")]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://[::1]:5180/")]
    [InlineData("http://mac.local:5180/")]
    [InlineData("http://192.168.1.20:5180/")]
    [InlineData("http://10.0.0.5/")]
    [InlineData("http://172.16.0.9/")]
    [InlineData("http://172.31.255.1/")]
    public void AllowsSecureOrLocalAddresses(string url) =>
        Assert.True(ApiUrlPolicy.IsAllowed(new Uri(url)));

    [Theory]
    [InlineData("http://example.com/")]
    [InlineData("http://myserver.example:5180/")]
    [InlineData("http://172.32.0.1/")]
    [InlineData("http://8.8.8.8/")]
    public void RejectsPlainHttpToRemoteHosts(string url) =>
        Assert.False(ApiUrlPolicy.IsAllowed(new Uri(url)));

    [Fact]
    public async Task LoginAndRegisterRefuseRemotePlainHttp()
    {
        var api = new ApiClient(new HttpClient(new StubApi()));
        var url = new Uri("http://example.com/");

        var login = await Assert.ThrowsAsync<ApiException>(() =>
            api.LoginAsync(url, "a@b.c", "x", TestContext.Current.CancellationToken)
        );
        var register = await Assert.ThrowsAsync<ApiException>(() =>
            api.RegisterAsync(url, "a@b.c", "x", TestContext.Current.CancellationToken)
        );

        Assert.Equal(ApiUrlPolicy.HttpsRequiredMessage, login.Message);
        Assert.Equal(ApiUrlPolicy.HttpsRequiredMessage, register.Message);
    }
}
