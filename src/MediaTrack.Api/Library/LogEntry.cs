using MediaTrack.Api.Data;
using MediaTrack.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediaTrack.Api.Library;

public sealed class LogEntry : Entity
{
    public const int MaxReviewLength = 20_000;

    public Guid LibraryEntryId { get; init; }
    public DateOnly? StartedOn { get; set; }
    public DateOnly? FinishedOn { get; set; }
    public string? Review { get; set; }
    public bool ContainsSpoilers { get; set; }
    public List<LogScore> Scores { get; set; } = [];

    public void Apply(SaveLogEntryRequest request)
    {
        StartedOn = request.StartedOn;
        FinishedOn = request.FinishedOn;
        Review = string.IsNullOrWhiteSpace(request.Review) ? null : request.Review;
        ContainsSpoilers = request.ContainsSpoilers;
        Scores = request
            .Scores.Select(s => new LogScore { Criterion = s.Key, Value = s.Value })
            .ToList();
        DeletedAt = null;
    }

    public LogEntryResponse ToResponse()
    {
        var scores = Scores.ToDictionary(s => s.Criterion, s => s.Value);
        return new(
            Id,
            LibraryEntryId,
            StartedOn,
            FinishedOn,
            scores,
            Criteria.OverallStars(scores),
            Review,
            ContainsSpoilers,
            UpdatedAt
        );
    }
}

public sealed class LogScore
{
    public required string Criterion { get; init; }
    public int Value { get; init; }
}

public sealed class LogEntryConfiguration : IEntityTypeConfiguration<LogEntry>
{
    public void Configure(EntityTypeBuilder<LogEntry> builder)
    {
        builder.HasOne<LibraryEntry>().WithMany().HasForeignKey(l => l.LibraryEntryId);
        builder.Property(l => l.Review).HasMaxLength(LogEntry.MaxReviewLength);
        builder.OwnsMany(
            l => l.Scores,
            score =>
            {
                score.ToTable("LogScores");
                score.Property(s => s.Criterion).HasMaxLength(32);
            }
        );
    }
}
