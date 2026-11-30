using System.Globalization;
using System.Text.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Catalog;

public sealed class TmdbClient(HttpClient http)
{
    public static readonly Uri BaseAddress = new("https://api.themoviedb.org/3/");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public async Task<IReadOnlyList<CatalogItem>> SearchAsync(
        MediaType type,
        string query,
        CancellationToken cancellationToken
    )
    {
        var page = await GetAsync<SearchPage>(
            $"search/{PathSegment(type)}?query={Uri.EscapeDataString(query)}",
            cancellationToken
        );
        return page.Results.Select(t => ToCatalogItem(t, type)).ToList();
    }

    public async Task<CatalogItem> GetItemAsync(
        MediaType type,
        string externalId,
        CancellationToken cancellationToken
    ) =>
        ToCatalogItem(
            await GetAsync<TmdbTitle>(
                $"{PathSegment(type)}/{Uri.EscapeDataString(externalId)}",
                cancellationToken
            ),
            type
        );

    public async Task<IReadOnlyList<TmdbSeason>> GetSeasonsAsync(
        string showId,
        CancellationToken cancellationToken
    ) =>
        (await GetAsync<TmdbShow>($"tv/{Uri.EscapeDataString(showId)}", cancellationToken)).Seasons;

    public async Task<IReadOnlyList<TmdbEpisode>> GetEpisodesAsync(
        string showId,
        int seasonNumber,
        CancellationToken cancellationToken
    ) =>
        (
            await GetAsync<TmdbSeasonDetails>(
                $"tv/{Uri.EscapeDataString(showId)}/season/{seasonNumber}",
                cancellationToken
            )
        ).Episodes;

    public static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(
            value,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date
        )
            ? date
            : null;

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken) =>
        (await http.GetFromJsonAsync<T>(path, Json, cancellationToken))!;

    private static string PathSegment(MediaType type) =>
        type switch
        {
            MediaType.Movie => "movie",
            MediaType.TvShow => "tv",
            _ => throw new ArgumentOutOfRangeException(
                nameof(type),
                type,
                "TMDB has movies and TV only."
            ),
        };

    private static CatalogItem ToCatalogItem(TmdbTitle title, MediaType type) =>
        new(
            CatalogSource.Tmdb,
            title.Id.ToString(CultureInfo.InvariantCulture),
            type,
            title.Title ?? title.Name ?? "",
            ParseDate(title.ReleaseDate ?? title.FirstAirDate)?.Year,
            title.PosterPath is null
                ? null
                : new Uri($"https://image.tmdb.org/t/p/w500{title.PosterPath}"),
            title.Overview
        );

    private sealed record SearchPage(List<TmdbTitle> Results);

    // Movies use title/release_date, shows use name/first_air_date.
    private sealed record TmdbTitle(
        int Id,
        string? Title,
        string? Name,
        string? ReleaseDate,
        string? FirstAirDate,
        string? PosterPath,
        string? Overview
    );

    private sealed record TmdbShow(List<TmdbSeason> Seasons);

    private sealed record TmdbSeasonDetails(List<TmdbEpisode> Episodes);
}

public sealed record TmdbSeason(int SeasonNumber, string Name, int EpisodeCount, string? AirDate);

public sealed record TmdbEpisode(
    int SeasonNumber,
    int EpisodeNumber,
    string Name,
    string? AirDate,
    int? Runtime
);
