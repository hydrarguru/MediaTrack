using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MediaTrack.Api.Catalog;

public sealed partial class TmdbRefresher(
    AppDbContext db,
    TmdbClient tmdb,
    ILogger<TmdbRefresher> logger
)
{
    // TMDB's terms forbid caching its data for longer than 6 months; refresh with a month to spare.
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(150);

    // shortcut: fixed batch per run, raise it or loop if more than this many items go stale per day.
    private const int BatchSize = 100;

    public async Task<int> RefreshStaleAsync(CancellationToken cancellationToken)
    {
        var cutoff = DateTimeOffset.UtcNow - MaxAge;
        var stale = await db
            .MediaItems.Where(i => i.Source == CatalogSource.Tmdb && i.FetchedAt < cutoff)
            .OrderBy(i => i.FetchedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        var refreshed = 0;
        foreach (var item in stale)
        {
            try
            {
                item.Update(await tmdb.GetItemAsync(item.Type, item.ExternalId, cancellationToken));
                refreshed++;
            }
            catch (HttpRequestException e)
            {
                LogRefreshFailed(item.Type, item.ExternalId, e.StatusCode);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return refreshed;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Could not refresh TMDB {Type} {ExternalId} (status {StatusCode})"
    )]
    private partial void LogRefreshFailed(
        MediaType type,
        string externalId,
        System.Net.HttpStatusCode? statusCode
    );
}
