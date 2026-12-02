import SwiftUI

#if os(iOS)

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
        @State private var searchPath = NavigationPath()
        @State private var libraryType: MediaType = .movie

        var body: some View {
            TabView(selection: $selectedDestination) {
                NavigationStack(path: $homePath) {
                    HomeView(api: api)
                        .navigationDestination(for: LibraryEntry.self) { entry in
                            ItemDetailView(api: api, entry: entry)
                        }
                }
                .toolbar(.hidden, for: .tabBar)
                .tag(Destination.home)

                NavigationStack(path: $libraryPath) {
                    LibraryView(api: api, type: $libraryType)
                        .navigationDestination(for: LibraryEntry.self) { entry in
                            ItemDetailView(api: api, entry: entry)
                        }
                }
                .toolbar(.hidden, for: .tabBar)
                .tag(Destination.library)

                NavigationStack(path: $searchPath) {
                    SearchView(api: api)
                }
                .toolbar(.hidden, for: .tabBar)
                .tag(Destination.search)
            }
            .safeAreaInset(edge: .bottom, spacing: 0) {
                PillTabBar(selection: $selectedDestination, onReselect: popToRoot)
                    .padding(.bottom, Metrics.tabBarOffset)
            }
        }

        private func popToRoot(_ destination: Destination) {
            switch destination {
            case .home: homePath = NavigationPath()
            case .library: libraryPath = NavigationPath()
            case .search: searchPath = NavigationPath()
            }
        }
    }

#endif
