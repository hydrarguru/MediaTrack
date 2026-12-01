import Foundation
import Observation

@MainActor
@Observable
final class SearchModel {
    private(set) var results: [CatalogItem] = []
    private(set) var addedIDs: Set<String> = []
    private(set) var isLoading = false
    private(set) var errorMessage: String?

    private var searchGeneration = 0

    nonisolated init() {}

    var showsGoogleBooksFooter: Bool {
        results.contains { $0.source == .googleBooks }
    }

    func search(api: any MediaTrackAPI, type: MediaType, query: String) async {
        let text = query.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !text.isEmpty else { return }

        searchGeneration += 1
        let generation = searchGeneration
        isLoading = true
        errorMessage = nil

        do {
            let found = try await api.search(type: type, query: text)
            guard generation == searchGeneration, !Task.isCancelled else { return }
            results = found
        } catch is CancellationError {
            return
        } catch {
            guard generation == searchGeneration, !Task.isCancelled else { return }
            errorMessage = error.localizedDescription
        }

        if generation == searchGeneration {
            isLoading = false
        }
    }

    func add(api: any MediaTrackAPI, item: CatalogItem, status: LibraryStatus) async {
        errorMessage = nil
        do {
            _ = try await api.add(
                AddToLibraryRequest(
                    id: UUID.v7(),
                    source: item.source,
                    externalId: item.externalId,
                    type: item.type,
                    status: status
                )
            )
            addedIDs.insert(item.id)
        } catch {
            errorMessage = error.localizedDescription
        }
    }

    func clear() {
        searchGeneration += 1
        results = []
        errorMessage = nil
        isLoading = false
    }
}
