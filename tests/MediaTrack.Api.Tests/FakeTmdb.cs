using System.Net;
using System.Text;

namespace MediaTrack.Api.Tests;

public sealed class FakeTmdb : HttpMessageHandler
{
    public bool IsDown { get; set; }
    public List<Uri> Requests { get; } = [];
    public List<string?> AuthorizationHeaders { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        Requests.Add(request.RequestUri!);
        AuthorizationHeaders.Add(request.Headers.Authorization?.ToString());

        if (IsDown)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }

        var path = request.RequestUri!.AbsolutePath;
        var json = path.EndsWith("/search/movie", StringComparison.Ordinal)
            ? """
                {"page":1,"total_pages":1,"total_results":2,"results":[
                  {"id":949,"title":"Heat","release_date":"1995-12-15","poster_path":"/heat.jpg","overview":"A heist."},
                  {"id":5,"title":"Undated","release_date":"","poster_path":null,"overview":""}
                ]}
                """
            : MovieDetails(path[(path.LastIndexOf('/') + 1)..]);

        return Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            }
        );
    }

    private static string MovieDetails(string id) => $$"""
        {"id":{{id}},"title":"Movie {{id}}","release_date":"2001-02-03","poster_path":"/{{id}}.jpg","overview":"Details"}
        """;
}
