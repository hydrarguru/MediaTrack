import SwiftUI

struct SearchResultsList: View {
    let results: [CatalogItem]
    let addedIDs: Set<String>
    let onAdd: (CatalogItem) -> Void

    var body: some View {
        VStack(spacing: 0) {
            ForEach(Array(results.enumerated()), id: \.element.id) { index, item in
                SearchResultRow(item: item, isAdded: addedIDs.contains(item.id)) {
                    onAdd(item)
                }
                if index < results.count - 1 {
                    Divider()
                }
            }
        }
    }
}

struct SearchResultRow: View {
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
                .frame(minHeight: Metrics.minHitTarget)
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
