import SwiftUI

struct CoverImage: View {
    let url: URL?

    @Environment(\.colorScheme) private var colorScheme

    var body: some View {
        Color.clear
            .aspectRatio(2.0 / 3.0, contentMode: .fit)
            .overlay {
                AsyncImage(url: url) { image in
                    image
                        .resizable()
                        .scaledToFill()
                } placeholder: {
                    Palette.fill
                }
            }
            .clipShape(
                RoundedRectangle(cornerRadius: Metrics.radiusCover, style: .continuous)
            )
            .shadow(
                color: .black.opacity(colorScheme == .light ? 0.18 : 0),
                radius: 8,
                y: 6
            )
            .accessibilityHidden(true)
    }
}
