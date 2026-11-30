using MediaTrack.Contracts;

namespace MediaTrack.Api.Catalog;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var catalog = app.MapGroup("/api/catalog").RequireAuthorization();
        catalog.MapGet("/movies", (string query, TmdbClient tmdb, CancellationToken ct) =>
            SearchAsync(MediaType.Movie, query, tmdb, ct)
        );
        catalog.MapGet("/tv", (string query, TmdbClient tmdb, CancellationToken ct) =>
            SearchAsync(MediaType.TvShow, query, tmdb, ct)
        );
    }

    public static IResult CatalogUnavailable() =>
        Results.Problem(
            statusCode: StatusCodes.Status502BadGateway,
            title: "The catalog is unavailable. Try again later."
        );

    private static async Task<IResult> SearchAsync(
        MediaType type,
        string query,
        TmdbClient tmdb,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]> { ["query"] = ["Enter a search term."] }
            );
        }

        try
        {
            return Results.Ok(await tmdb.SearchAsync(type, query.Trim(), cancellationToken));
        }
        catch (HttpRequestException)
        {
            return CatalogUnavailable();
        }
    }
}
