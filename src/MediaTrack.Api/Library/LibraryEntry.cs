using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediaTrack.Api.Library;

public sealed class LibraryEntry : Entity
{
    public Guid UserId { get; init; }
    public Guid MediaItemId { get; init; }
    public MediaItem MediaItem { get; init; } = null!;
    public LibraryStatus Status { get; set; }

    public LibraryEntryResponse ToResponse() =>
        new(Id, MediaItem.ToCatalogItem(), Status, UpdatedAt);
}

public sealed class LibraryEntryConfiguration : IEntityTypeConfiguration<LibraryEntry>
{
    public void Configure(EntityTypeBuilder<LibraryEntry> builder)
    {
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
        builder.HasOne<User>().WithMany().HasForeignKey(e => e.UserId);
        // Includes soft-deleted rows: re-adding an item restores its entry and history.
        builder.HasIndex(e => new { e.UserId, e.MediaItemId }).IsUnique();
    }
}
