import SwiftUI

enum MacDestination: Hashable {
    case home
    case library(MediaType)
    case search
}

struct MacShellView: View {
    let api: APIClient

    @Environment(AppModel.self) private var app
    @State private var selection: MacDestination? = .home
    @State private var path = NavigationPath()

    var body: some View {
        NavigationSplitView {
            List(selection: $selection) {
                Label("Home", systemImage: "house")
                    .tag(MacDestination.home)
                Section("Library") {
                    ForEach(MediaType.allCases) { type in
                        Label(type.pluralTitle, systemImage: Self.icon(for: type))
                            .tag(MacDestination.library(type))
                    }
                }
                Label("Search", systemImage: "magnifyingglass")
                    .tag(MacDestination.search)
            }
            .listStyle(.sidebar)
            .toolbar(removing: .sidebarToggle)
            .navigationSplitViewColumnWidth(min: 180, ideal: 200, max: 280)
            .safeAreaInset(edge: .bottom) {
                VStack(spacing: 0) {
                    Divider()
                    accountMenu
                }
            }
        } detail: {
            NavigationStack(path: $path) {
                destinationView
                    .navigationDestination(for: LibraryEntry.self) { entry in
                        ItemDetailView(api: api, entry: entry)
                    }
            }
        }
        .onChange(of: selection) { _, _ in
            path = NavigationPath()
        }
    }

    @ViewBuilder
    private var destinationView: some View {
        switch selection {
        case .library(let type):
            LibraryView(api: api, type: .constant(type))
        case .search:
            SearchView(api: api)
        case .home, nil:
            HomeView(api: api)
        }
    }

    private var accountMenu: some View {
        Menu {
            Button("Sign out", role: .destructive) {
                app.logOut()
            }
        } label: {
            Label("Account", systemImage: "person.crop.circle")
                .frame(maxWidth: .infinity, alignment: .leading)
        }
        .menuStyle(.borderlessButton)
        .padding(Metrics.space8)
    }

    private static func icon(for type: MediaType) -> String {
        switch type {
        case .movie: return "film"
        case .tvShow: return "tv"
        case .book: return "book"
        case .game: return "gamecontroller"
        }
    }
}
