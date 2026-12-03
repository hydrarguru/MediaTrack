using MediaTrack.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace MediaTrack.Api.Library;

internal static class LibraryQueries
{
    public static Task<LibraryEntry?> FindOwnEntryAsync(
        this AppDbContext db,
        Guid userId,
        Guid entryId,
        CancellationToken cancellationToken
    ) =>
        db
            .LibraryEntries.Include(e => e.MediaItem)
            .FirstOrDefaultAsync(e => e.Id == entryId && e.UserId == userId, cancellationToken);
}
