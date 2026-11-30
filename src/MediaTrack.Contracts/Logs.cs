namespace MediaTrack.Contracts;

public sealed record SaveLogEntryRequest(
    DateOnly? StartedOn,
    DateOnly? FinishedOn,
    IReadOnlyDictionary<string, int> Scores,
    string? Review,
    bool ContainsSpoilers
);

public sealed record LogEntryResponse(
    Guid Id,
    Guid LibraryEntryId,
    DateOnly? StartedOn,
    DateOnly? FinishedOn,
    IReadOnlyDictionary<string, int> Scores,
    double? OverallStars,
    string? Review,
    bool ContainsSpoilers,
    DateTimeOffset UpdatedAt
);
