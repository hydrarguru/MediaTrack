import Foundation
import Observation

@MainActor
@Observable
final class LibraryModel {
    private(set) var entries: [LibraryEntry] = []
    private(set) var isLoading = false
    private(set) var errorMessage: String?
    private var loadedType: MediaType?

    nonisolated init() {}

    func load(api: any MediaTrackAPI, type: MediaType) async {
        if loadedType != type {
            entries = []
            loadedType = type
        }
        isLoading = true
        errorMessage = nil
        defer { isLoading = false }

        do {
            let fetched = try await api.library(type: type)
            guard !Task.isCancelled else { return }
            entries = fetched
        } catch is CancellationError {
            return
        } catch {
            guard !Task.isCancelled else { return }
            errorMessage = error.localizedDescription
        }
    }
}

enum LibrarySort: String, CaseIterable, Identifiable {
    case recentlyUpdated
    case title

    var id: String { rawValue }

    var label: String {
        switch self {
        case .recentlyUpdated: return "Recently updated"
        case .title: return "Title"
        }
    }
}
