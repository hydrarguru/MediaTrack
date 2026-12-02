import Foundation
import Observation

@MainActor
@Observable
final class HomeModel {
    private(set) var home: HomeResponse?
    private(set) var isLoading = false
    private(set) var errorMessage: String?

    var searchQuery = ""
    var searchType: MediaType = .movie {
        didSet {
            search.clear()
            hasSearched = false
        }
    }
    var searchStatus: LibraryStatus = .planned
    private(set) var hasSearched = false
    let search = SearchModel()

    var hero: LibraryEntry? { home?.inProgress.first }

    var otherInProgress: [LibraryEntry] { Array(home?.inProgress.dropFirst() ?? []) }

    var inProgress: [LibraryEntry] { home?.inProgress ?? [] }

    var showsSearchResults: Bool {
        !searchQuery.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
            || !search.results.isEmpty
    }

    nonisolated init() {}

    func updateSearchQuery(_ text: String) {
        searchQuery = text
        hasSearched = false
        if text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
            search.clear()
        }
    }

    func performSearch(api: any MediaTrackAPI) async {
        guard !searchQuery.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty else {
            search.clear()
            hasSearched = false
            return
        }
        let submitted = searchQuery
        hasSearched = false
        await search.search(api: api, type: searchType, query: submitted)
        hasSearched = search.errorMessage == nil && searchQuery == submitted
    }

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
