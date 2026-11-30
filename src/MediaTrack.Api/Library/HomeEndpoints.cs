using System.Security.Claims;
using MediaTrack.Api.Auth;
using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MediaTrack.Api.Library;

public static class HomeEndpoints
{
    private const int InProgressLimit = 20;
    private const int RecentLogLimit = 10;

    public static void MapHomeEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/home", GetAsync).RequireAuthorization();

    private static async Task<IResult> GetAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken
    )
    {
        var userId = user.GetUserId();
        var entries = db.LibraryEntries.Include(e => e.MediaItem).Where(e => e.UserId == userId);

        var inProgress = await entries
            .Where(e => e.Status == LibraryStatus.InProgress)
            .OrderByDescending(e => e.UpdatedAt)
            .Take(InProgressLimit)
            .ToListAsync(cancellationToken);

        var recentLogs = await db
            .LogEntries.Join(entries, l => l.LibraryEntryId, e => e.Id, (l, e) => new { l, e })
            .OrderByDescending(x => x.l.UpdatedAt)
            .Take(RecentLogLimit)
            .ToListAsync(cancellationToken);

        return Results.Ok(
            new HomeResponse(
                inProgress.Select(e => e.ToResponse()).ToList(),
                recentLogs
                    .Select(x => new RecentLogResponse(x.e.ToResponse(), x.l.ToResponse()))
                    .ToList()
            )
        );
    }
}
