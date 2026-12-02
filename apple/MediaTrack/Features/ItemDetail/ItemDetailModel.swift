import Foundation
import Observation

@MainActor
@Observable
final class ItemDetailModel {
    var status: LibraryStatus
    private(set) var logs: [LogEntry] = []
    private(set) var isLoading = false
    private(set) var errorMessage: String?

    init(status: LibraryStatus) {
        self.status = status
    }

    func load(api: any MediaTrackAPI, entry: LibraryEntry) async {
        isLoading = true
        errorMessage = nil
        defer { isLoading = false }

        do {
            logs = try await api.logs(for: entry.id)
        } catch is CancellationError {
            return
        } catch {
            errorMessage = error.localizedDescription
        }
    }

    func setStatus(
        _ newStatus: LibraryStatus,
        api: any MediaTrackAPI,
        entry: LibraryEntry
    ) async {
        let previousStatus = status
        status = newStatus
        errorMessage = nil

        do {
            _ = try await api.add(
                AddToLibraryRequest(
                    id: UUID.v7(),
                    source: entry.item.source,
                    externalId: entry.item.externalId,
                    type: entry.item.type,
                    status: newStatus
                )
            )
        } catch {
            status = previousStatus
            errorMessage = error.localizedDescription
        }
    }
}
