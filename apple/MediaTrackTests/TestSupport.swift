import Foundation

@testable import MediaTrack

enum Fixtures {
    static func catalogItem(
        type: MediaType = .movie,
        title: String = "Heat",
        externalId: String = "949",
        source: CatalogSource = .tmdb,
        year: Int? = 1995
    ) -> CatalogItem {
        CatalogItem(
            source: source,
            externalId: externalId,
            type: type,
            title: title,
            year: year,
            coverUrl: nil,
            overview: nil,
            creator: nil
        )
    }

    static func libraryEntry(
        id: UUID = UUID(),
        item: CatalogItem = Fixtures.catalogItem(),
        status: LibraryStatus = .inProgress,
        updatedAt: Date = Date(timeIntervalSince1970: 1_800_000_000)
    ) -> LibraryEntry {
        LibraryEntry(id: id, item: item, status: status, updatedAt: updatedAt)
    }

    static func log(
        id: UUID = UUID(),
        entryID: UUID = UUID(),
        review: String? = nil,
        containsSpoilers: Bool = false
    ) -> LogEntry {
        LogEntry(
            id: id,
            libraryEntryId: entryID,
            startedOn: nil,
            finishedOn: nil,
            scores: ["story": 7],
            overallStars: 3.5,
            review: review,
            containsSpoilers: containsSpoilers,
            updatedAt: Date(timeIntervalSince1970: 1_800_000_000)
        )
    }

    static let emptyHome = HomeResponse(inProgress: [], recentLogs: [])
}

actor StubAPI: MediaTrackAPI {
    private let homeResponse: HomeResponse
    private let homeError: APIError?
    private let libraryResponse: [LibraryEntry]
    private let libraryError: APIError?
    private let searchResponse: [CatalogItem]
    private let searchError: APIError?
    private let logsResponse: [LogEntry]
    private let logsError: APIError?
    private let addResponse: LibraryEntry
    private let addError: APIError?
    private var healthResults: [Result<Bool, APIError>]

    private(set) var addRequests: [AddToLibraryRequest] = []

    init(
        home: HomeResponse = Fixtures.emptyHome,
        homeError: APIError? = nil,
        library: [LibraryEntry] = [],
        libraryError: APIError? = nil,
        search: [CatalogItem] = [],
        searchError: APIError? = nil,
        logs: [LogEntry] = [],
        logsError: APIError? = nil,
        addResponse: LibraryEntry = Fixtures.libraryEntry(),
        addError: APIError? = nil,
        health: [Result<Bool, APIError>] = [.success(true)]
    ) {
        homeResponse = home
        self.homeError = homeError
        libraryResponse = library
        self.libraryError = libraryError
        searchResponse = search
        self.searchError = searchError
        logsResponse = logs
        self.logsError = logsError
        self.addResponse = addResponse
        self.addError = addError
        healthResults = health
    }

    func checkHealth() async throws -> Bool {
        let next =
            healthResults.count > 1
            ? healthResults.removeFirst()
            : healthResults.first ?? .success(true)
        return try next.get()
    }

    func home() async throws -> HomeResponse {
        if let homeError {
            throw homeError
        }
        return homeResponse
    }

    func library(type: MediaType) async throws -> [LibraryEntry] {
        if let libraryError {
            throw libraryError
        }
        return libraryResponse
    }

    func search(type: MediaType, query: String) async throws -> [CatalogItem] {
        if let searchError {
            throw searchError
        }
        return searchResponse
    }

    func logs(for entryID: UUID) async throws -> [LogEntry] {
        if let logsError {
            throw logsError
        }
        return logsResponse
    }

    func add(_ request: AddToLibraryRequest) async throws -> LibraryEntry {
        addRequests.append(request)
        if let addError {
            throw addError
        }
        return addResponse
    }
}
