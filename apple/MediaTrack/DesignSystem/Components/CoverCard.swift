import SwiftUI

struct CoverCard: View {
    let entry: LibraryEntry

    var body: some View {
        VStack(alignment: .leading, spacing: Metrics.space8) {
            CoverImage(url: entry.item.coverUrl)
            Text(entry.item.title)
                .font(TypeRamp.headline)
                .foregroundStyle(Palette.label)
                .lineLimit(2)
                .fixedSize(horizontal: false, vertical: true)
                .multilineTextAlignment(.leading)
            Text(meta)
                .font(TypeRamp.footnote)
                .foregroundStyle(Palette.secondaryLabel)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .accessibilityElement(children: .ignore)
        .accessibilityLabel(accessibilityLabel)
        .accessibilityAddTraits(.isButton)
    }

    private var meta: String {
        if let year = entry.item.year {
            return "\(year) · \(entry.status.label)"
        }
        return entry.status.label
    }

    private var accessibilityLabel: String {
        var parts = [entry.item.title]
        if let year = entry.item.year {
            parts.append(String(year))
        }
        parts.append(entry.status.label)
        return parts.joined(separator: ", ")
    }
}
