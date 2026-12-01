import Foundation

enum LibraryStatus: String, Codable, CaseIterable, Identifiable, Sendable {
    case planned = "Planned"
    case inProgress = "InProgress"
    case completed = "Completed"
    case onHold = "OnHold"
    case dropped = "Dropped"

    var id: String { rawValue }

    var label: String {
        switch self {
        case .planned: return "Planned"
        case .inProgress: return "In progress"
        case .completed: return "Completed"
        case .onHold: return "On hold"
        case .dropped: return "Dropped"
        }
    }
}

struct LibraryEntry: Codable, Identifiable, Hashable, Sendable {
    let id: UUID
    let item: CatalogItem
    let status: LibraryStatus
    let updatedAt: Date
}

struct AddToLibraryRequest: Encodable, Sendable {
    let id: UUID
    let source: CatalogSource
    let externalId: String
    let type: MediaType
    let status: LibraryStatus
}
