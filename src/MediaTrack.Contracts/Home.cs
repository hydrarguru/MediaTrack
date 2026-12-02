namespace MediaTrack.Contracts;

public sealed record HomeResponse(
    IReadOnlyList<LibraryEntryResponse> InProgress,
    IReadOnlyList<RecentLogResponse> RecentLogs,
    IReadOnlyList<EpisodeProgress>? EpisodeProgress = null
);

public sealed record RecentLogResponse(LibraryEntryResponse Entry, LogEntryResponse Log);

public sealed record EpisodeProgress(
    Guid EntryId,
    int WatchedCount,
    int LastSeason,
    int LastEpisode
);
