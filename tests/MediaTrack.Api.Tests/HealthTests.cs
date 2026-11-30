using System.Net;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class HealthTests(ApiFactory api)
{
    [Fact]
    public async Task HealthReturnsOkWhenDatabaseIsReachable()
    {
        using var client = api.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
