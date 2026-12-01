import Foundation

struct HomeResponse: Codable, Sendable {
    let inProgress: [LibraryEntry]
    let recentLogs: [RecentLog]
}

struct RecentLog: Codable, Identifiable, Equatable, Sendable {
    let entry: LibraryEntry
    let log: LogEntry

    var id: UUID { log.id }
}
