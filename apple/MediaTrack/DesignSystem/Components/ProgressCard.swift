import SwiftUI

struct ProgressCard: View {
    let entry: LibraryEntry
    var progress: EpisodeProgress?

    @State private var isHovering = false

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
                Text(progressText)
                    .font(TypeRamp.footnote.weight(.semibold))
                    .foregroundStyle(Palette.progressCardForeground)
            }
            Spacer(minLength: 0)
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
        .clipShape(shape)
        .overlay {
            shape.fill(Color.white.opacity(isHovering ? 0.1 : 0))
        }
        .scaleEffect(isHovering ? 1.02 : 1)
        .animation(.easeOut(duration: 0.12), value: isHovering)
        .onHover { isHovering = $0 }
        #if os(macOS)
            .pointerStyle(.link)
        #endif
        .contentShape(Rectangle())
        .accessibilityElement(children: .ignore)
        .accessibilityLabel(accessibilityLabel)
        .accessibilityAddTraits(.isButton)
    }

    private var shape: RoundedRectangle {
        RoundedRectangle(cornerRadius: Metrics.radiusCell, style: .continuous)
    }

    private var meta: String {
        [entry.item.type.singularTitle, entry.item.year.map(String.init), entry.status.label]
            .compactMap { $0 }
            .joined(separator: " · ")
    }

    var progressText: String {
        guard entry.item.type == .tvShow else {
            return "Updated \(entry.updatedAt.formatted(.dateTime.month(.abbreviated).day()))"
        }
        guard let progress else { return "No episodes watched yet" }
        let noun = progress.watchedCount == 1 ? "episode" : "episodes"
        return
            "\(progress.watchedCount) \(noun) watched · last S\(progress.lastSeason)E\(progress.lastEpisode)"
    }

    private var accessibilityLabel: String {
        [entry.item.title, entry.item.year.map(String.init), entry.status.label, progressText]
            .compactMap { $0 }
            .joined(separator: ", ")
    }
}
