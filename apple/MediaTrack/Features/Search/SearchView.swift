import SwiftUI

struct SearchView: View {
    let api: APIClient

    @State private var model = SearchModel()
    @State private var type: MediaType = .movie
    @State private var addAs: LibraryStatus = .planned
    @State private var query = ""

    var body: some View {
        List {
            Section {
                Picker("Media type", selection: $type) {
                    ForEach(MediaType.allCases) { mediaType in
                        Text(mediaType.pluralTitle).tag(mediaType)
                    }
                }
                .pickerStyle(.segmented)
            }

            if let errorMessage = model.errorMessage {
                Section {
                    ErrorBanner(message: errorMessage)
                }
            }

            if model.isLoading {
                Section {
                    ProgressView()
                        .frame(maxWidth: .infinity)
                }
            }

            if model.results.isEmpty && !model.isLoading {
                Section {
                    EmptyState(message: "Search for a title to add it to your library.")
                }
            } else {
                Section {
                    ForEach(model.results) { item in
                        SearchResultRow(
                            item: item,
                            isAdded: model.addedIDs.contains(item.id)
                        ) {
                            Task {
                                await model.add(api: api, item: item, status: addAs)
                            }
                        }
                    }

                    #if os(iOS)
                        if model.showsGoogleBooksFooter {
                            HStack {
                                Spacer(minLength: 0)
                                PoweredByGoogle()
                            }
                            .listRowBackground(Color.clear)
                        }
                    #endif
                }
            }
        }
        .groupedListStyle()
        .scrollContentBackground(.hidden)
        .background(Palette.groupedBackground)
        .navigationTitle("Search")
        .searchable(text: $query, prompt: "Search by title")
        .onSubmit(of: .search) {
            Task { await search() }
        }
        .onChange(of: type) { _, _ in
            model.clear()
        }
        .toolbar {
            ToolbarItem(placement: .primaryAction) {
                Menu {
                    Picker("Add as", selection: $addAs) {
                        ForEach(LibraryStatus.allCases) { status in
                            Text(status.label).tag(status)
                        }
                    }
                } label: {
                    Label("Add as", systemImage: "plus.circle")
                }
            }
        }
    }

    private func search() async {
        await model.search(api: api, type: type, query: query)
    }
}

private struct SearchResultRow: View {
    let item: CatalogItem
    let isAdded: Bool
    let add: () -> Void

    var body: some View {
        HStack(alignment: .top, spacing: Metrics.space12) {
            CoverImage(url: item.coverUrl)
                .frame(width: 60)

            VStack(alignment: .leading, spacing: Metrics.space4) {
                titleLine
                if let byline = item.byline {
                    Text(byline)
                        .font(TypeRamp.subheadline)
                        .foregroundStyle(Palette.secondaryLabel)
                }
                if let overview = item.overview, !overview.isEmpty {
                    Text(overview)
                        .font(TypeRamp.footnote)
                        .foregroundStyle(Palette.secondaryLabel)
                        .lineLimit(3)
                }
                if let googleBooksURL {
                    Link("View on Google Books", destination: googleBooksURL)
                        .font(TypeRamp.footnote)
                        .frame(minHeight: Metrics.minHitTarget, alignment: .leading)
                }
            }

            Spacer(minLength: 0)

            if isAdded {
                Label("Added", systemImage: "checkmark")
                    .font(TypeRamp.footnote)
                    .foregroundStyle(Palette.secondaryLabel)
                    .labelStyle(.titleAndIcon)
            } else {
                Button("Add") {
                    add()
                }
                .buttonStyle(.bordered)
                .controlSize(.large)
                .accessibilityLabel("Add \(item.title)")
            }
        }
        .padding(.vertical, Metrics.space4)
    }

    private var titleLine: some View {
        Group {
            if let year = item.year {
                Text("\(item.title) (\(year))")
            } else {
                Text(item.title)
            }
        }
        .font(TypeRamp.headline)
        .foregroundStyle(Palette.label)
        .lineLimit(2)
    }

    private var googleBooksURL: URL? {
        guard item.source == .googleBooks else { return nil }
        let identifier =
            item.externalId.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed)
            ?? item.externalId
        return URL(string: "https://books.google.com/books?id=\(identifier)")
    }
}
