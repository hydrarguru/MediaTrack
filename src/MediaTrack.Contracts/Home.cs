namespace MediaTrack.Contracts;

public sealed record HomeResponse(
    IReadOnlyList<LibraryEntryResponse> InProgress,
    IReadOnlyList<RecentLogResponse> RecentLogs
);

public sealed record RecentLogResponse(LibraryEntryResponse Entry, LogEntryResponse Log);
