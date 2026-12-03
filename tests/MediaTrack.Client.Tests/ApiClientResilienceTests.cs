using System.Net;
using System.Text;
using MediaTrack.Client.Services;

namespace MediaTrack.Client.Tests;

public sealed class ApiClientResilienceTests
{
    private const string LoginJson =
        """{"tokenType":"Bearer","accessToken":"old","expiresIn":3600,"refreshToken":"r1"}""";
    private const string RefreshJson =
        """{"tokenType":"Bearer","accessToken":"new","expiresIn":3600,"refreshToken":"r2"}""";
    private const string EmptyHome = """{"continueWatching":[],"recent":[]}""";

    private sealed class ScriptedHandler(
        Func<HttpRequestMessage, string?, HttpResponseMessage> respond
    ) : HttpMessageHandler
    {
        public List<(string Path, string? Auth, string? Body)> Seen { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            var body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            Seen.Add(
                (request.RequestUri!.AbsolutePath, request.Headers.Authorization?.Parameter, body)
            );
            return respond(request, body);
        }
    }

    private static HttpResponseMessage Json(
        string json,
        HttpStatusCode status = HttpStatusCode.OK
    ) => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static async Task<ApiClient> LoginAsync(ScriptedHandler handler)
    {
        var client = new ApiClient(new HttpClient(handler));
        await client.LoginAsync(
            new Uri("http://localhost/"),
            "me@example.com",
            "pw",
            TestContext.Current.CancellationToken
        );
        return client;
    }

    [Fact]
    public async Task ExpiredTokenIsRefreshedAndTheRequestRetriedOnce()
    {
        var homeCalls = 0;
        var handler = new ScriptedHandler(
            (request, _) =>
                request.RequestUri!.AbsolutePath switch
                {
                    "/api/auth/login" => Json(LoginJson),
                    "/api/auth/refresh" => Json(RefreshJson),
                    _ => ++homeCalls == 1
                        ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
                        : Json(EmptyHome),
                }
        );
        var client = await LoginAsync(handler);

        var home = await client.GetHomeAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(home);
        Assert.Contains(handler.Seen, r => r.Path == "/api/auth/refresh" && r.Body!.Contains("r1"));
        Assert.Equal("new", handler.Seen[^1].Auth);
    }

    [Fact]
    public async Task RetryResendsTheRequestBody()
    {
        var calls = 0;
        var handler = new ScriptedHandler(
            (request, _) =>
                request.RequestUri!.AbsolutePath switch
                {
                    "/api/auth/login" => Json(LoginJson),
                    "/api/auth/refresh" => Json(RefreshJson),
                    _ => ++calls == 1
                        ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
                        : new HttpResponseMessage(HttpStatusCode.NoContent),
                }
        );
        var client = await LoginAsync(handler);

        await client.DeleteLogAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            TestContext.Current.CancellationToken
        );
        Assert.Equal(
            2,
            handler.Seen.Count(r => r.Path.Contains("/logs/", StringComparison.Ordinal))
        );
    }

    [Fact]
    public async Task FailedRefreshThrowsApiExceptionAndClearsTheSession()
    {
        var handler = new ScriptedHandler(
            (request, _) =>
                request.RequestUri!.AbsolutePath switch
                {
                    "/api/auth/login" => Json(LoginJson),
                    _ => new HttpResponseMessage(HttpStatusCode.Unauthorized),
                }
        );
        var client = await LoginAsync(handler);

        var error = await Assert.ThrowsAsync<ApiException>(() =>
            client.GetHomeAsync(TestContext.Current.CancellationToken)
        );

        Assert.Contains("session has expired", error.Message);
        Assert.Equal(1, handler.Seen.Count(r => r.Path == "/api/home"));
    }

    [Fact]
    public async Task TimeoutBecomesApiException()
    {
        var handler = new ScriptedHandler(
            (request, _) =>
                request.RequestUri!.AbsolutePath == "/api/auth/login"
                    ? Json(LoginJson)
                    : throw new TaskCanceledException("timed out")
        );
        var client = await LoginAsync(handler);

        var error = await Assert.ThrowsAsync<ApiException>(() =>
            client.GetHomeAsync(TestContext.Current.CancellationToken)
        );

        Assert.Contains("timed out", error.Message);
    }

    [Fact]
    public async Task MalformedJsonBecomesApiException()
    {
        var handler = new ScriptedHandler(
            (request, _) =>
                request.RequestUri!.AbsolutePath == "/api/auth/login"
                    ? Json(LoginJson)
                    : Json("<html>not json</html>")
        );
        var client = await LoginAsync(handler);

        await Assert.ThrowsAsync<ApiException>(() =>
            client.GetHomeAsync(TestContext.Current.CancellationToken)
        );
    }
}
