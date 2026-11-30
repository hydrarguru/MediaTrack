using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Catalog;

public sealed class IgdbClient(
    HttpClient http,
    IConfiguration configuration,
    IgdbClient.TokenCache tokens
)
{
    private const string Fields =
        "fields name,first_release_date,cover.image_id,summary,"
        + "involved_companies.developer,involved_companies.company.name;";

    // Main game, expansion, standalone expansion, remake, remaster, expanded game, port.
    // Without this, bundles, fan mods and small DLC outrank the base game.
    private const string TrackableGameTypes = "game_type = (0,2,4,8,9,10,11)";

    private static readonly Uri GamesUrl = new("https://api.igdb.com/v4/games");

    public async Task<IReadOnlyList<CatalogItem>> SearchAsync(
        string query,
        CancellationToken cancellationToken
    ) =>
        (
            await QueryAsync(
                // The search string is double-quoted; quotes inside it have no documented escape.
                $"search \"{query.Replace("\"", "", StringComparison.Ordinal)}\"; {Fields} "
                    + $"where version_parent = null & {TrackableGameTypes}; limit 20;",
                cancellationToken
            )
        )
            .Select(ToCatalogItem)
            .ToList();

    public async Task<CatalogItem> GetItemAsync(string gameId, CancellationToken cancellationToken)
    {
        var games = long.TryParse(
            gameId,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var id
        )
            ? await QueryAsync($"{Fields} where id = {id};", cancellationToken)
            : [];
        return games is [var game]
            ? ToCatalogItem(game)
            : throw new HttpRequestException(
                "IGDB has no such game.",
                null,
                HttpStatusCode.NotFound
            );
    }

    private async Task<List<Game>> QueryAsync(string body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, GamesUrl)
        {
            Content = new StringContent(body),
        };
        request.Headers.Add("Client-ID", Setting("Igdb:ClientId"));
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            await GetAccessTokenAsync(cancellationToken)
        );
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<Game>>(cancellationToken))!;
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        await tokens.Lock.WaitAsync(cancellationToken);
        try
        {
            if (tokens.Value is null || DateTimeOffset.UtcNow >= tokens.ExpiresAt)
            {
                var url =
                    "https://id.twitch.tv/oauth2/token"
                    + $"?client_id={Uri.EscapeDataString(Setting("Igdb:ClientId"))}"
                    + $"&client_secret={Uri.EscapeDataString(Setting("Igdb:ClientSecret"))}"
                    + "&grant_type=client_credentials";
                using var response = await http.PostAsync(url, null, cancellationToken);
                response.EnsureSuccessStatusCode();
                var token = (await response.Content.ReadFromJsonAsync<Token>(cancellationToken))!;
                tokens.Value = token.AccessToken;
                tokens.ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn - 60);
            }
            return tokens.Value;
        }
        finally
        {
            tokens.Lock.Release();
        }
    }

    private string Setting(string key) =>
        configuration[key]
        ?? throw new InvalidOperationException($"{key} is not configured. See docs/setup.md.");

    private static CatalogItem ToCatalogItem(Game game) =>
        new(
            CatalogSource.Igdb,
            game.Id.ToString(CultureInfo.InvariantCulture),
            MediaType.Game,
            game.Name,
            game.FirstReleaseDate is { } released
                ? DateTimeOffset.FromUnixTimeSeconds(released).Year
                : null,
            game.Cover is { } cover
                ? new Uri(
                    $"https://images.igdb.com/igdb/image/upload/t_cover_big/{cover.ImageId}.jpg"
                )
                : null,
            game.Summary,
            game.InvolvedCompanies?.Where(c => c.Developer).Select(c => c.Company.Name).ToList()
                is { Count: > 0 } developers
                ? string.Join(", ", developers)
                : null
        );

    // Typed clients are transient, so the access token lives in a singleton.
    public sealed class TokenCache
    {
        public SemaphoreSlim Lock { get; } = new(1, 1);
        public string? Value { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
    }

    private sealed record Token(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] long ExpiresIn
    );

    private sealed record Game(
        long Id,
        string Name,
        [property: JsonPropertyName("first_release_date")] long? FirstReleaseDate,
        Cover? Cover,
        string? Summary,
        [property: JsonPropertyName("involved_companies")] List<InvolvedCompany>? InvolvedCompanies
    );

    private sealed record Cover([property: JsonPropertyName("image_id")] string ImageId);

    private sealed record InvolvedCompany(bool Developer, Company Company);

    private sealed record Company(string Name);
}
