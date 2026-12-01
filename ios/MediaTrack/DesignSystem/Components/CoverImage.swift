import SwiftUI

struct CoverImage: View {
    let url: URL?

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
            .accessibilityHidden(true)
    }
}
