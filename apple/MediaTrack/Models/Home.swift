import Foundation

struct HomeResponse: Codable, Sendable {
    let inProgress: [LibraryEntry]
    let recentLogs: [RecentLog]
    var episodeProgress: [EpisodeProgress]? = nil

    func progress(for entry: LibraryEntry) -> EpisodeProgress? {
        episodeProgress?.first { $0.entryId == entry.id }
    }
}

struct EpisodeProgress: Codable, Equatable, Sendable {
    let entryId: UUID
    let watchedCount: Int
    let lastSeason: Int
    let lastEpisode: Int
}

struct RecentLog: Codable, Identifiable, Equatable, Sendable {
    let entry: LibraryEntry
    let log: LogEntry

    var id: UUID { log.id }
}
