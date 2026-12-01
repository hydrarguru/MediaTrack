import SwiftUI

enum Destination: Hashable {
    case home
    case library
    case search
}

struct MainTabView: View {
    let api: APIClient

    @State private var selectedDestination: Destination = .home
    @State private var homePath = NavigationPath()
    @State private var libraryPath = NavigationPath()
    @State private var libraryType: MediaType = .movie

    var body: some View {
        TabView(selection: $selectedDestination) {
            NavigationStack(path: $homePath) {
                HomeView(api: api)
                    .navigationDestination(for: LibraryEntry.self) { entry in
                        ItemDetailView(api: api, entry: entry)
                    }
            }
            .tabItem {
                Label("Home", systemImage: "house")
            }
            .tag(Destination.home)

            NavigationStack(path: $libraryPath) {
                LibraryView(api: api, type: $libraryType)
                    .navigationDestination(for: LibraryEntry.self) { entry in
                        ItemDetailView(api: api, entry: entry)
                    }
            }
            .tabItem {
                Label("Library", systemImage: "books.vertical")
            }
            .tag(Destination.library)

            NavigationStack {
                SearchView(api: api)
            }
            .tabItem {
                Label("Search", systemImage: "magnifyingglass")
            }
            .tag(Destination.search)
        }
    }
}
