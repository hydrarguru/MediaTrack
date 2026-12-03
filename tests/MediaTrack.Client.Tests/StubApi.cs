using System.Net;
using System.Text;
using MediaTrack.Client.Services;

namespace MediaTrack.Client.Tests;

public sealed class StubApi : HttpMessageHandler
{
    private readonly Dictionary<string, (HttpStatusCode Status, string Json)> _routes = [];

    private readonly Dictionary<string, TaskCompletionSource> _holds = [];

    public List<(HttpMethod Method, string PathAndQuery, string? Body)> Requests { get; } = [];

    public TaskCompletionSource Hold(string method, string pathAndQuery) =>
        _holds[$"{method} {pathAndQuery}"] = new TaskCompletionSource();

    public bool IsUnreachable { get; set; }

    public Exception? FailureOnce { get; set; }

    public StubApi On(
        string method,
        string pathAndQuery,
        string json,
        HttpStatusCode status = HttpStatusCode.OK
    )
    {
        _routes[$"{method} {pathAndQuery}"] = (status, json);
        return this;
    }

    public StubApi WithLogin() =>
        On(
            "POST",
            "/api/auth/login",
            """{"tokenType":"Bearer","accessToken":"token","expiresIn":3600,"refreshToken":"r"}"""
        );

    public async Task<ApiClient> LoggedInClientAsync()
    {
        var client = new ApiClient(new HttpClient(WithLogin()));
        await client.LoginAsync(new Uri("http://localhost/"), "me@example.com", "pw");
        return client;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        if (FailureOnce is { } failure)
        {
            FailureOnce = null;
            throw failure;
        }

        if (IsUnreachable)
        {
            throw new HttpRequestException("unreachable");
        }

        var body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request.Method, request.RequestUri!.PathAndQuery, body));
        if (_holds.TryGetValue($"{request.Method} {request.RequestUri.PathAndQuery}", out var hold))
        {
            await hold.Task;
        }
        return
            _routes.TryGetValue(
                $"{request.Method} {request.RequestUri.PathAndQuery}",
                out var route
            ) || _routes.TryGetValue($"{request.Method} *", out route)
            ? new HttpResponseMessage(route.Status)
            {
                Content = new StringContent(route.Json, Encoding.UTF8, "application/json"),
            }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    public static string Movie(
        string id,
        string title,
        string status = "Planned",
        int year = 2000
    ) =>
        $$"""{"id":"{{Guid.CreateVersion7()}}","item":{{CatalogMovie(id, title, year)}},"status":"{{status}}","updatedAt":"2026-11-30T10:00:00+00:00"}""";

    public static string CatalogMovie(string id, string title, int year = 2000) =>
        $$"""{"source":"Tmdb","externalId":"{{id}}","type":"Movie","title":"{{title}}","year":{{year}},"coverUrl":null,"overview":""}""";
}
