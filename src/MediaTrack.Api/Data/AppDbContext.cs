using System.Linq.Expressions;
using MediaTrack.Api.Library;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediaTrack.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<MediaItem> MediaItems => Set<MediaItem>();
    public DbSet<LibraryEntry> LibraryEntries => Set<LibraryEntry>();
    public DbSet<LogEntry> LogEntries => Set<LogEntry>();
    public DbSet<EpisodeWatch> EpisodeWatches => Set<EpisodeWatch>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        HideSoftDeletedRows(builder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampUpdatedAt();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void StampUpdatedAt()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }

    private static void HideSoftDeletedRows(ModelBuilder builder)
    {
        foreach (var type in builder.Model.GetEntityTypes())
        {
            if (!typeof(Entity).IsAssignableFrom(type.ClrType))
            {
                continue;
            }

            var row = Expression.Parameter(type.ClrType, "row");
            var deletedAt = Expression.Property(row, nameof(Entity.DeletedAt));
            var notDeleted = Expression.Equal(deletedAt, Expression.Constant(null));
            type.SetQueryFilter(Expression.Lambda(notDeleted, row));
        }
    }
}
