import SwiftUI

struct ProgressCard: View {
    let entry: LibraryEntry

    var body: some View {
        HStack(spacing: Metrics.space16) {
            CoverImage(url: entry.item.coverUrl)
                .frame(width: Metrics.progressCardCoverWidth)
            VStack(alignment: .leading, spacing: Metrics.space4) {
                Text(entry.item.title)
                    .font(TypeRamp.title3)
                    .foregroundStyle(Palette.progressCardForeground)
                    .lineLimit(2)
                Text(meta)
                    .font(TypeRamp.footnote)
                    .foregroundStyle(Palette.progressCardForeground.opacity(0.85))
            }
            Spacer(minLength: 0)
            HStack(spacing: Metrics.space4) {
                Text("Open")
                    .font(TypeRamp.headline)
                Image(systemName: "chevron.right")
                    .font(TypeRamp.footnote.weight(.semibold))
            }
            .foregroundStyle(Palette.progressCardForeground)
        }
        .padding(Metrics.space16)
        .frame(height: Metrics.progressCardHeight)
        .background {
            ZStack {
                Palette.fill
                AsyncImage(url: entry.item.coverUrl) { image in
                    image
                        .resizable()
                        .scaledToFill()
                        .blur(radius: 28)
                } placeholder: {
                    Color.clear
                }
                Palette.progressCardScrim
            }
            .clipped()
        }
        .clipShape(RoundedRectangle(cornerRadius: Metrics.radiusCell, style: .continuous))
        .contentShape(Rectangle())
        .accessibilityElement(children: .ignore)
        .accessibilityLabel(accessibilityLabel)
        .accessibilityAddTraits(.isButton)
    }

    private var meta: String {
        [entry.item.type.singularTitle, entry.item.year.map(String.init), entry.status.label]
            .compactMap { $0 }
            .joined(separator: " · ")
    }

    private var accessibilityLabel: String {
        [entry.item.title, entry.item.year.map(String.init), entry.status.label]
            .compactMap { $0 }
            .joined(separator: ", ")
    }
}
