using System.Security.Claims;
using MediaTrack.Api.Auth;
using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MediaTrack.Api.Library;

public static class LogEndpoints
{
    public static void MapLogEndpoints(this IEndpointRouteBuilder app)
    {
        var logs = app.MapGroup("/api/library/{entryId:guid}/logs").RequireAuthorization();
        logs.MapGet("/", ListAsync);
        logs.MapPut("/{logId:guid}", SaveAsync);
        logs.MapDelete("/{logId:guid}", RemoveAsync);
    }

    private static async Task<IResult> ListAsync(
        Guid entryId,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken
    )
    {
        if (await FindLibraryEntryAsync(db, user, entryId, cancellationToken) is null)
        {
            return Results.NotFound();
        }

        var logs = await db
            .LogEntries.Where(l => l.LibraryEntryId == entryId)
            .OrderByDescending(l => l.FinishedOn ?? l.StartedOn)
            .ThenByDescending(l => l.UpdatedAt)
            .ToListAsync(cancellationToken);
        return Results.Ok(logs.Select(l => l.ToResponse()));
    }

    private static async Task<IResult> SaveAsync(
        Guid entryId,
        Guid logId,
        SaveLogEntryRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken
    )
    {
        var entry = await FindLibraryEntryAsync(db, user, entryId, cancellationToken);
        if (entry is null)
        {
            return Results.NotFound();
        }

        request = request with { Scores = request.Scores ?? new Dictionary<string, int>() };
        var errors = Validate(request, entry.MediaItem.Type);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var log = await db
            .LogEntries.IgnoreQueryFilters()
            .FirstOrDefaultAsync(l => l.Id == logId, cancellationToken);
        if (log is not null && log.LibraryEntryId != entryId)
        {
            return Results.Conflict();
        }

        var created = log is null;
        log ??= db.LogEntries.Add(new LogEntry { Id = logId, LibraryEntryId = entryId }).Entity;
        log.Apply(request);
        await db.SaveChangesAsync(cancellationToken);

        return created
            ? Results.Created($"/api/library/{entryId}/logs/{logId}", log.ToResponse())
            : Results.Ok(log.ToResponse());
    }

    private static async Task<IResult> RemoveAsync(
        Guid entryId,
        Guid logId,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken
    )
    {
        if (await FindLibraryEntryAsync(db, user, entryId, cancellationToken) is null)
        {
            return Results.NotFound();
        }

        var log = await db.LogEntries.FirstOrDefaultAsync(
            l => l.Id == logId && l.LibraryEntryId == entryId,
            cancellationToken
        );
        if (log is null)
        {
            return Results.NotFound();
        }

        log.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static Task<LibraryEntry?> FindLibraryEntryAsync(
        AppDbContext db,
        ClaimsPrincipal user,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        var userId = user.GetUserId();
        return db
            .LibraryEntries.Include(e => e.MediaItem)
            .FirstOrDefaultAsync(e => e.Id == entryId && e.UserId == userId, cancellationToken);
    }

    private static Dictionary<string, string[]> Validate(
        SaveLogEntryRequest request,
        MediaType type
    )
    {
        var errors = new Dictionary<string, string[]>();
        var known = Criteria.For(type).Select(c => c.Key).ToHashSet();
        foreach (var (criterion, score) in request.Scores)
        {
            if (!known.Contains(criterion))
            {
                errors[$"scores.{criterion}"] = [$"'{criterion}' is not a criterion for {type}."];
            }
            else if (score is < Criteria.MinScore or > Criteria.MaxScore)
            {
                errors[$"scores.{criterion}"] =
                [
                    "Scores range from 1 (half a star) to 10 (five stars).",
                ];
            }
        }

        if (request.StartedOn > request.FinishedOn)
        {
            errors["finishedOn"] = ["The finish date can't be before the start date."];
        }
        if (request.Review?.Length > LogEntry.MaxReviewLength)
        {
            errors["review"] = [$"Reviews can be at most {LogEntry.MaxReviewLength} characters."];
        }
        return errors;
    }
}
