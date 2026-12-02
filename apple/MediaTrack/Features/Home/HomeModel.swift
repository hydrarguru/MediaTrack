import Foundation
import Observation

@MainActor
@Observable
final class HomeModel {
    private(set) var home: HomeResponse?
    private(set) var isLoading = false
    private(set) var errorMessage: String?

    var hero: LibraryEntry? { home?.inProgress.first }

    var otherInProgress: [LibraryEntry] { Array(home?.inProgress.dropFirst() ?? []) }

    var inProgress: [LibraryEntry] { home?.inProgress ?? [] }

    nonisolated init() {}

    func load(api: any MediaTrackAPI) async {
        guard !isLoading else { return }
        isLoading = true
        errorMessage = nil
        defer { isLoading = false }

        do {
            home = try await api.home()
        } catch is CancellationError {
            return
        } catch {
            errorMessage = error.localizedDescription
        }
    }
}
