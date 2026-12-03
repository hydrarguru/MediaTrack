using System.Net;
using System.Net.Http.Json;
using MediaTrack.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediaTrack.Api.Tests;

[Collection(nameof(ApiTests))]
public sealed class AuthTests(ApiFactory api)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task OwnerCanLogIn()
    {
        using var client = await api.CreateOwnerClientAsync();

        var response = await client.GetAsync("/api/library?type=Movie", _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RegistrationIsClosedOnceAnAccountExists()
    {
        using var _ = await api.CreateOwnerClientAsync();
        using var stranger = api.CreateClient();

        var response = await stranger.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = "stranger@example.com", Password = "Stranger-password-1" },
            _ct
        );

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ConcurrentFirstRegistrationsCreateOnlyOneAccount()
    {
        await using var fresh = new ApiFactory();
        await fresh.InitializeAsync();
        using var client = fresh.CreateClient();

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 8)
                .Select(i =>
                    client.PostAsJsonAsync(
                        "/api/auth/register",
                        new { Email = $"racer{i}@example.com", Password = "Racer-password-1" },
                        _ct
                    )
                )
        );

        using var scope = fresh.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, responses.Count(r => r.IsSuccessStatusCode));
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Forbidden));
        Assert.Equal(1, await db.Users.CountAsync(_ct));
    }

    [Theory]
    [InlineData("/api/library?type=Movie")]
    [InlineData("/api/catalog/movies?query=heat")]
    public async Task ProtectedEndpointsRejectAnonymousCalls(string url)
    {
        using var client = api.CreateClient();

        var response = await client.GetAsync(url, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
