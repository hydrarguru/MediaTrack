using System.Net;
using System.Security.Claims;
using MediaTrack.Api.Auth;
using MediaTrack.Api.Catalog;
using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MediaTrack.Api.Library;

public static class EpisodeEndpoints
{
    public static void MapEpisodeEndpoints(this IEndpointRouteBuilder app)
    {
        var show = app.MapGroup("/api/library/{entryId:guid}").RequireAuthorization();
        show.MapGet("/seasons", ListSeasonsAsync);
        show.MapGet("/seasons/{season:int}", ListEpisodesAsync);
        show.MapPut("/episodes/{season:int}/{episode:int}", MarkAsync);
        show.MapDelete("/episodes/{season:int}/{episode:int}", UnmarkAsync);
    }

    private static async Task<IResult> ListSeasonsAsync(
        Guid entryId,
        ClaimsPrincipal user,
        AppDbContext db,
        TmdbClient tmdb,
        CancellationToken cancellationToken
    )
    {
        var (show, problem) = await FindShowAsync(db, user, entryId, cancellationToken);
        if (show is null)
        {
            return problem!;
        }

        IReadOnlyList<TmdbSeason> seasons;
        try
        {
            seasons = await tmdb.GetSeasonsAsync(show.MediaItem.ExternalId, cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return Results.NotFound();
        }
        catch (HttpRequestException)
        {
            return CatalogEndpoints.CatalogUnavailable();
        }

        var watched = await db
            .EpisodeWatches.Where(w => w.LibraryEntryId == entryId)
            .GroupBy(w => w.SeasonNumber)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken);

        return Results.Ok(
            seasons
                .OrderBy(s => s.SeasonNumber == 0 ? int.MaxValue : s.SeasonNumber)
                .Select(s => new SeasonSummary(
                    s.SeasonNumber,
                    s.Name,
                    s.EpisodeCount,
                    watched.GetValueOrDefault(s.SeasonNumber),
                    TmdbClient.ParseDate(s.AirDate)
                ))
        );
    }

    private static async Task<IResult> ListEpisodesAsync(
        Guid entryId,
        int season,
        ClaimsPrincipal user,
        AppDbContext db,
        TmdbClient tmdb,
        CancellationToken cancellationToken
    )
    {
        var (show, problem) = await FindShowAsync(db, user, entryId, cancellationToken);
        if (show is null)
        {
            return problem!;
        }

        IReadOnlyList<TmdbEpisode> episodes;
        try
        {
            episodes = await tmdb.GetEpisodesAsync(
                show.MediaItem.ExternalId,
                season,
                cancellationToken
            );
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return Results.NotFound();
        }
        catch (HttpRequestException)
        {
            return CatalogEndpoints.CatalogUnavailable();
        }

        var watches = await db
            .EpisodeWatches.Where(w => w.LibraryEntryId == entryId && w.SeasonNumber == season)
            .ToDictionaryAsync(w => w.EpisodeNumber, cancellationToken);

        return Results.Ok(
            episodes.Select(e =>
            {
                var watch = watches.GetValueOrDefault(e.EpisodeNumber);
                return new EpisodeResponse(
                    e.SeasonNumber,
                    e.EpisodeNumber,
                    e.Name,
                    TmdbClient.ParseDate(e.AirDate),
                    e.Runtime,
                    watch?.WatchedOn,
                    watch?.Note
                );
            })
        );
    }

    private static async Task<IResult> MarkAsync(
        Guid entryId,
        int season,
        int episode,
        MarkEpisodeRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken
    )
    {
        var (show, problem) = await FindShowAsync(db, user, entryId, cancellationToken);
        if (show is null)
        {
            return problem!;
        }
        if (season < 0)
        {
            return Problems.Invalid("season", "Seasons start at 0.");
        }
        if (episode < 1)
        {
            return Problems.Invalid("episode", "Episodes start at 1.");
        }
        if (request.WatchedOn is not { } watchedOn)
        {
            return Problems.Invalid("watchedOn", "A watched date is required.");
        }
        if (request.Note?.Length > EpisodeWatch.MaxNoteLength)
        {
            return Problems.Invalid(
                "note",
                $"Notes can be at most {EpisodeWatch.MaxNoteLength} characters."
            );
        }

        var watch = await db
            .EpisodeWatches.IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                w =>
                    w.LibraryEntryId == entryId
                    && w.SeasonNumber == season
                    && w.EpisodeNumber == episode,
                cancellationToken
            );
        watch ??= db
            .EpisodeWatches.Add(
                new EpisodeWatch
                {
                    Id = Guid.CreateVersion7(),
                    LibraryEntryId = entryId,
                    SeasonNumber = season,
                    EpisodeNumber = episode,
                }
            )
            .Entity;
        watch.WatchedOn = watchedOn;
        watch.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note;
        watch.DeletedAt = null;
        show.UpdatedAt = DateTimeOffset.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (LibraryEndpoints.IsUniqueViolation(e))
        {
            db.ChangeTracker.Clear();
            return await MarkAsync(entryId, season, episode, request, user, db, cancellationToken);
        }
        return Results.NoContent();
    }

    private static async Task<IResult> UnmarkAsync(
        Guid entryId,
        int season,
        int episode,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken
    )
    {
        var (show, problem) = await FindShowAsync(db, user, entryId, cancellationToken);
        if (show is null)
        {
            return problem!;
        }

        var watch = await db.EpisodeWatches.FirstOrDefaultAsync(
            w =>
                w.LibraryEntryId == entryId
                && w.SeasonNumber == season
                && w.EpisodeNumber == episode,
            cancellationToken
        );
        if (watch is null)
        {
            return Results.NotFound();
        }

        watch.DeletedAt = DateTimeOffset.UtcNow;
        show.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<(LibraryEntry? Show, IResult? Problem)> FindShowAsync(
        AppDbContext db,
        ClaimsPrincipal user,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        var entry = await db.FindOwnEntryAsync(user.GetUserId(), entryId, cancellationToken);
        return entry switch
        {
            null => (null, Results.NotFound()),
            { MediaItem.Type: not MediaType.TvShow } => (
                null,
                Problems.Invalid("entryId", "Seasons and episodes exist only for TV shows.")
            ),
            _ => (entry, null),
        };
    }
}
