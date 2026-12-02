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
    @State private var connection = ConnectionModel()
    @State private var isAccountPopoverShown = false
    @State private var isConnectionDetailsShown = false

    var body: some View {
        NavigationSplitView {
            List(selection: $selection) {
                Label("Home", systemImage: "house")
                    .tag(MacDestination.home)
                Label("Search", systemImage: "magnifyingglass")
                    .tag(MacDestination.search)
                Divider()
                Section("Library") {
                    ForEach(MediaType.allCases) { type in
                        Label(type.pluralTitle, systemImage: Self.icon(for: type))
                            .tag(MacDestination.library(type))
                    }
                }
            }
            .listStyle(.sidebar)
            .toolbar(removing: .sidebarToggle)
            .navigationSplitViewColumnWidth(min: 180, ideal: 200, max: 280)
            .safeAreaInset(edge: .bottom) {
                VStack(spacing: 0) {
                    Divider()
                    VStack(spacing: Metrics.space4) {
                        connectionStatus
                        accountMenu
                    }
                    .padding(.vertical, Metrics.space8)
                }
            }
            .task {
                await connection.poll(api: api, interval: .seconds(30))
            }
        } detail: {
            NavigationStack(path: $path) {
                destinationView
                    .toolbar(.hidden, for: .windowToolbar)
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

    private var connectionStatus: some View {
        footerRow {
            Circle()
                .fill(connectionColor)
                .frame(width: 8, height: 8)
                .accessibilityHidden(true)
        } title: {
            Text(connection.label)
        }
        .onHover { isConnectionDetailsShown = $0 }
        .popover(isPresented: $isConnectionDetailsShown, arrowEdge: .bottom) {
            Text(connection.details(server: api.baseURL))
                .font(TypeRamp.caption)
                .padding(Metrics.space12)
        }
        .accessibilityElement(children: .combine)
        .accessibilityLabel("API connection status: \(connection.label)")
    }

    private var connectionColor: Color {
        switch connection.state {
        case .connected: return Palette.statusOnline
        case .unreachable: return Palette.destructive
        case .checking: return Palette.secondaryLabel
        }
    }

    private var accountMenu: some View {
        Button {
            isAccountPopoverShown.toggle()
        } label: {
            footerRow {
                Image(systemName: "person.crop.circle")
            } title: {
                Text("Account")
            }
        }
        .buttonStyle(.plain)
        .popover(isPresented: $isAccountPopoverShown, arrowEdge: .top) {
            Button("Sign out", role: .destructive) {
                isAccountPopoverShown = false
                app.logOut()
            }
            .buttonStyle(.plain)
            .padding(Metrics.space12)
        }
    }

    private func footerRow<Icon: View, Title: View>(
        @ViewBuilder icon: () -> Icon,
        @ViewBuilder title: () -> Title
    ) -> some View {
        HStack(spacing: Metrics.space8) {
            icon()
                .frame(width: 22)
            title()
        }
        .font(TypeRamp.subheadline)
        .foregroundStyle(Palette.label)
        .frame(maxWidth: .infinity, minHeight: 28, alignment: .leading)
        .padding(.horizontal, Metrics.space16 + 2)
        .contentShape(Rectangle())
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
