using MediaTrack.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediaTrack.Api.Library;

public sealed class EpisodeWatch : Entity
{
    public const int MaxNoteLength = 500;

    public Guid LibraryEntryId { get; init; }
    public int SeasonNumber { get; init; }
    public int EpisodeNumber { get; init; }
    public DateOnly WatchedOn { get; set; }
    public string? Note { get; set; }
}

public sealed class EpisodeWatchConfiguration : IEntityTypeConfiguration<EpisodeWatch>
{
    public void Configure(EntityTypeBuilder<EpisodeWatch> builder)
    {
        builder.HasOne<LibraryEntry>().WithMany().HasForeignKey(w => w.LibraryEntryId);
        builder.Property(w => w.Note).HasMaxLength(EpisodeWatch.MaxNoteLength);
        // Includes unmarked (soft-deleted) rows: marking again restores the same row.
        builder
            .HasIndex(w => new
            {
                w.LibraryEntryId,
                w.SeasonNumber,
                w.EpisodeNumber,
            })
            .IsUnique();
    }
}
