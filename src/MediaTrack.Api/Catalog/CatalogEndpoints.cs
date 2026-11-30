using MediaTrack.Contracts;

namespace MediaTrack.Api.Catalog;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var catalog = app.MapGroup("/api/catalog").RequireAuthorization();
        catalog.MapGet("/movies", (string query, TmdbClient tmdb, CancellationToken ct) =>
            SearchAsync(query, q => tmdb.SearchAsync(MediaType.Movie, q, ct))
        );
        catalog.MapGet("/tv", (string query, TmdbClient tmdb, CancellationToken ct) =>
            SearchAsync(query, q => tmdb.SearchAsync(MediaType.TvShow, q, ct))
        );
        catalog.MapGet("/books", (string query, GoogleBooksClient books, CancellationToken ct) =>
            SearchAsync(query, q => books.SearchAsync(q, ct))
        );
        catalog.MapGet("/games", (string query, IgdbClient igdb, CancellationToken ct) =>
            SearchAsync(query, q => igdb.SearchAsync(q, ct))
        );
    }

    public static IResult CatalogUnavailable() =>
        Results.Problem(
            statusCode: StatusCodes.Status502BadGateway,
            title: "The catalog is unavailable. Try again later."
        );

    private static async Task<IResult> SearchAsync(
        string query,
        Func<string, Task<IReadOnlyList<CatalogItem>>> search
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
            return Results.Ok(await search(query.Trim()));
        }
        catch (HttpRequestException)
        {
            return CatalogUnavailable();
        }
    }
}
