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

    public async Task<IReadOnlyList<CatalogItem>> SearchMoviesAsync(
        string query,
        CancellationToken cancellationToken
    )
    {
        var page = await http.GetFromJsonAsync<SearchPage>(
            $"search/movie?query={Uri.EscapeDataString(query)}",
            Json,
            cancellationToken
        );
        return page!.Results.Select(ToCatalogItem).ToList();
    }

    public async Task<CatalogItem> GetMovieAsync(
        string externalId,
        CancellationToken cancellationToken
    )
    {
        var movie = await http.GetFromJsonAsync<TmdbMovie>(
            $"movie/{Uri.EscapeDataString(externalId)}",
            Json,
            cancellationToken
        );
        return ToCatalogItem(movie!);
    }

    private static CatalogItem ToCatalogItem(TmdbMovie movie) =>
        new(
            CatalogSource.Tmdb,
            movie.Id.ToString(CultureInfo.InvariantCulture),
            MediaType.Movie,
            movie.Title,
            ParseYear(movie.ReleaseDate),
            movie.PosterPath is null
                ? null
                : new Uri($"https://image.tmdb.org/t/p/w500{movie.PosterPath}"),
            movie.Overview
        );

    private static int? ParseYear(string? releaseDate) =>
        DateOnly.TryParseExact(
            releaseDate,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date
        )
            ? date.Year
            : null;

    private sealed record SearchPage(List<TmdbMovie> Results);

    private sealed record TmdbMovie(
        int Id,
        string Title,
        string? ReleaseDate,
        string? PosterPath,
        string? Overview
    );
}
