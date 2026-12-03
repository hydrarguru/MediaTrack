namespace MediaTrack.Contracts;

public sealed record SeasonSummary(
    int SeasonNumber,
    string Name,
    int EpisodeCount,
    int WatchedCount,
    DateOnly? AirDate
);

public sealed record EpisodeResponse(
    int SeasonNumber,
    int EpisodeNumber,
    string Name,
    DateOnly? AirDate,
    int? Runtime,
    DateOnly? WatchedOn,
    string? Note
);

public sealed record MarkEpisodeRequest(DateOnly? WatchedOn, string? Note);
