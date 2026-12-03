using System.Net;
using System.Security.Claims;
using MediaTrack.Api.Auth;
using MediaTrack.Api.Catalog;
using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MediaTrack.Api.Library;

public static class LibraryEndpoints
{
    public static void MapLibraryEndpoints(this IEndpointRouteBuilder app)
    {
        var library = app.MapGroup("/api/library").RequireAuthorization();
        library.MapGet("/", ListAsync);
        library.MapPost("/", AddAsync);
        library.MapDelete("/{id:guid}", RemoveAsync);
    }

    private static async Task<IResult> ListAsync(
        MediaType type,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken
    )
    {
        var userId = user.GetUserId();
        var entries = await db
            .LibraryEntries.Include(e => e.MediaItem)
            .Where(e => e.UserId == userId && e.MediaItem.Type == type)
            .OrderByDescending(e => e.UpdatedAt)
            .ToListAsync(cancellationToken);
        return Results.Ok(entries.Select(e => e.ToResponse()));
    }

    private static async Task<IResult> AddAsync(
        AddToLibraryRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        TmdbClient tmdb,
        GoogleBooksClient books,
        IgdbClient igdb,
        CancellationToken cancellationToken
    )
    {
        if (!IsSupported(request.Source, request.Type))
        {
            return Problems.Invalid(
                "source",
                "Supported: TMDB movies and TV shows, Google Books books, IGDB games."
            );
        }
        if (request.Id == Guid.Empty || string.IsNullOrWhiteSpace(request.ExternalId))
        {
            return Problems.Invalid("id", "Id and ExternalId are required.");
        }

        var userId = user.GetUserId();
        var sameId = await db
            .LibraryEntries.IgnoreQueryFilters()
            .Include(e => e.MediaItem)
            .FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);
        if (sameId is not null && sameId.UserId != userId)
        {
            return Results.Conflict();
        }
        if (sameId is { DeletedAt: null })
        {
            return Results.Ok(sameId.ToResponse());
        }

        MediaItem item;
        try
        {
            item = await FindOrFetchItemAsync(request, db, tmdb, books, igdb, cancellationToken);
        }
        catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return Problems.Invalid("externalId", "The catalog has no item with this id.");
        }
        catch (HttpRequestException)
        {
            return CatalogEndpoints.CatalogUnavailable();
        }

        if (sameId is not null && sameId.MediaItemId != item.Id)
        {
            return Results.Conflict();
        }

        var existing = await db
            .LibraryEntries.IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                e => e.UserId == userId && e.MediaItemId == item.Id,
                cancellationToken
            );
        if (existing is not null)
        {
            existing.DeletedAt = null;
            existing.Status = request.Status;
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(existing.ToResponse());
        }

        var entry = new LibraryEntry
        {
            Id = request.Id,
            UserId = userId,
            MediaItemId = item.Id,
            MediaItem = item,
            Status = request.Status,
        };
        db.LibraryEntries.Add(entry);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (IsUniqueViolation(e))
        {
            db.ChangeTracker.Clear();
            var winner = await db
                .LibraryEntries.IgnoreQueryFilters()
                .Include(x => x.MediaItem)
                .FirstOrDefaultAsync(
                    x =>
                        x.UserId == userId
                        && x.MediaItem.Source == request.Source
                        && x.MediaItem.ExternalId == request.ExternalId,
                    cancellationToken
                );
            return winner is null ? Results.Conflict() : Results.Ok(winner.ToResponse());
        }
        return Results.Created($"/api/library/{entry.Id}", entry.ToResponse());
    }

    internal static bool IsUniqueViolation(DbUpdateException e) =>
        e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static async Task<IResult> RemoveAsync(
        Guid id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken
    )
    {
        var entry = await db.FindOwnEntryAsync(user.GetUserId(), id, cancellationToken);
        if (entry is null)
        {
            return Results.NotFound();
        }

        entry.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<MediaItem> FindOrFetchItemAsync(
        AddToLibraryRequest request,
        AppDbContext db,
        TmdbClient tmdb,
        GoogleBooksClient books,
        IgdbClient igdb,
        CancellationToken cancellationToken
    )
    {
        var cached = await db.MediaItems.FirstOrDefaultAsync(
            i => i.Source == request.Source && i.ExternalId == request.ExternalId,
            cancellationToken
        );
        if (cached is not null)
        {
            return cached;
        }

        var item = MediaItem.From(
            request.Source switch
            {
                CatalogSource.GoogleBooks => await books.GetItemAsync(
                    request.ExternalId,
                    cancellationToken
                ),
                CatalogSource.Igdb => await igdb.GetItemAsync(
                    request.ExternalId,
                    cancellationToken
                ),
                _ => await tmdb.GetItemAsync(request.Type, request.ExternalId, cancellationToken),
            }
        );
        db.MediaItems.Add(item);
        return item;
    }

    private static bool IsSupported(CatalogSource source, MediaType type) =>
        (source, type)
            is
                (CatalogSource.Tmdb, MediaType.Movie or MediaType.TvShow)
                or
                (CatalogSource.GoogleBooks, MediaType.Book)
                or
                (CatalogSource.Igdb, MediaType.Game);
}
