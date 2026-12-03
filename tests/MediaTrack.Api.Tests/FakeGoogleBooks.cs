using System.Net;
using System.Text;

namespace MediaTrack.Api.Tests;

public sealed class FakeGoogleBooks : HttpMessageHandler
{
    public bool IsDown { get; set; }
    public List<Uri> Requests { get; } = [];
    public List<string?> ApiKeys { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        var uri = request.RequestUri!;
        Requests.Add(uri);
        ApiKeys.Add(
            request.Headers.TryGetValues("X-Goog-Api-Key", out var keys) ? keys.Single() : null
        );
        if (IsDown)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }

        var json = uri.AbsolutePath.EndsWith("/volumes", StringComparison.Ordinal)
            ? uri.Query.Contains("q=nothing", StringComparison.Ordinal)
                ? """{"kind":"books#volumes","totalItems":0}"""
                : """
                    {"kind":"books#volumes","totalItems":2,"items":[
                      {"id":"dune1","volumeInfo":{"title":"Dune","subtitle":"Deluxe Edition","authors":["Frank Herbert"],"publishedDate":"1965",
                        "description":"A <b>desert</b> planet.","imageLinks":{"smallThumbnail":"http://books.google.com/s.jpg","thumbnail":"http://books.google.com/t.jpg"} } },
                      {"id":"anon2","volumeInfo":{"title":"Untitled Notes","publishedDate":"2005-11"}}
                    ]}
                    """
            : Volume(uri.AbsolutePath[(uri.AbsolutePath.LastIndexOf('/') + 1)..]);

        return Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            }
        );
    }

    private static string Volume(string id) => $$"""
        {"kind":"books#volume","id":"{{id}}","volumeInfo":{"title":"Book {{id}}","authors":["A. Writer","B. Writer"],"publishedDate":"2010-05-01",
          "imageLinks":{"thumbnail":"https://books.google.com/{{id}}.jpg"} } }
        """;
}
