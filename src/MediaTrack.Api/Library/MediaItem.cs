using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediaTrack.Api.Library;

public sealed class MediaItem : Entity
{
    public CatalogSource Source { get; init; }
    public required string ExternalId { get; init; }
    public MediaType Type { get; init; }
    public required string Title { get; set; }
    public int? Year { get; set; }
    public Uri? CoverUrl { get; set; }
    public string? Overview { get; set; }
    public string? Creator { get; set; }
    public DateTimeOffset FetchedAt { get; set; }
    public DateTimeOffset? RefreshFailedAt { get; set; }

    public static MediaItem From(CatalogItem item) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Source = item.Source,
            ExternalId = item.ExternalId,
            Type = item.Type,
            Title = item.Title,
            Year = item.Year,
            CoverUrl = item.CoverUrl,
            Overview = item.Overview,
            Creator = item.Creator,
            FetchedAt = DateTimeOffset.UtcNow,
        };

    public void Update(CatalogItem item)
    {
        Title = item.Title;
        Year = item.Year;
        CoverUrl = item.CoverUrl;
        Overview = item.Overview;
        Creator = item.Creator;
        FetchedAt = DateTimeOffset.UtcNow;
        RefreshFailedAt = null;
    }

    public CatalogItem ToCatalogItem() =>
        new(Source, ExternalId, Type, Title, Year, CoverUrl, Overview, Creator);
}

public sealed class MediaItemConfiguration : IEntityTypeConfiguration<MediaItem>
{
    public void Configure(EntityTypeBuilder<MediaItem> builder)
    {
        builder.Property(i => i.Source).HasConversion<string>().HasMaxLength(32);
        builder.Property(i => i.Type).HasConversion<string>().HasMaxLength(32);
        builder.Property(i => i.ExternalId).HasMaxLength(64);
        builder.Property(i => i.Title).HasMaxLength(512);
        builder.Property(i => i.Creator).HasMaxLength(512);
        builder.HasIndex(i => new { i.Source, i.ExternalId }).IsUnique();
    }
}
