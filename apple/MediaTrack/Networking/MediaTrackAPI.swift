import Foundation

protocol MediaTrackAPI: Sendable {
    func checkHealth() async throws -> Bool
    func home() async throws -> HomeResponse
    func library(type: MediaType) async throws -> [LibraryEntry]
    func search(type: MediaType, query: String) async throws -> [CatalogItem]
    func logs(for entryID: UUID) async throws -> [LogEntry]
    func add(_ request: AddToLibraryRequest) async throws -> LibraryEntry
}
