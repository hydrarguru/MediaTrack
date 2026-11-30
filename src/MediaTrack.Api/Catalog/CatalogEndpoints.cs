namespace MediaTrack.Api.Catalog;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGroup("/api/catalog").RequireAuthorization().MapGet("/movies", SearchMoviesAsync);

    public static IResult CatalogUnavailable() =>
        Results.Problem(
            statusCode: StatusCodes.Status502BadGateway,
            title: "The movie catalog is unavailable. Try again later."
        );

    private static async Task<IResult> SearchMoviesAsync(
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
            return Results.Ok(await tmdb.SearchMoviesAsync(query.Trim(), cancellationToken));
        }
        catch (HttpRequestException)
        {
            return CatalogUnavailable();
        }
    }
}
