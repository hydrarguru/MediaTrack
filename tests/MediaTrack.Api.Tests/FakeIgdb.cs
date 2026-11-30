using System.Net;
using System.Text;

namespace MediaTrack.Api.Tests;

public sealed class FakeIgdb : HttpMessageHandler
{
    public bool IsDown { get; set; }
    public int TokenRequests { get; private set; }
    public List<(HttpRequestMessage Request, string Body)> GameRequests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        if (IsDown)
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }

        if (request.RequestUri!.Host == "id.twitch.tv")
        {
            TokenRequests++;
            return Json(
                """{"access_token":"igdb-access-token","expires_in":5587808,"token_type":"bearer"}"""
            );
        }

        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        GameRequests.Add((request, body));
        if (body.Contains("search \"nothing\"", StringComparison.Ordinal))
        {
            return Json("[]");
        }

        var id = body.Split("where id = ").ElementAtOrDefault(1)?.Split(';')[0];
        return Json(
            id is null
                ? """
                [{"id":1025,"name":"Zelda","first_release_date":1538129354,"cover":{"id":1,"image_id":"co1abc"},"summary":"Hero.",
                  "involved_companies":[{"id":1,"developer":true,"company":{"id":9,"name":"Nintendo EAD"} },
                                        {"id":2,"developer":false,"company":{"id":10,"name":"Nintendo"} }]},
                 {"id":7,"name":"Bare"}]
                """
            : id == "404" ? "[]"
            : $$"""
            [{"id":{{id}},"name":"Game {{id}}","first_release_date":1262304000,"cover":{"id":2,"image_id":"co{{id}}"},
              "involved_companies":[{"id":3,"developer":true,"company":{"id":11,"name":"Studio A"} },
                                    {"id":4,"developer":true,"company":{"id":12,"name":"Studio B"} }]}]
            """
        );
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
}
