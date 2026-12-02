import SwiftUI

struct HeroBackdrop: View {
    let url: URL?

    var body: some View {
        Palette.fill
            .overlay {
                AsyncImage(url: url) { image in
                    image
                        .resizable()
                        .scaledToFill()
                        .blur(radius: 30)
                } placeholder: {
                    Color.clear
                }
            }
            .overlay {
                LinearGradient(
                    stops: [
                        .init(color: .clear, location: 0.2),
                        .init(color: Palette.background, location: 1),
                    ],
                    startPoint: .top,
                    endPoint: .bottom
                )
            }
            .overlay(alignment: .top) {
                LinearGradient(
                    colors: [.black.opacity(0.4), .clear],
                    startPoint: .top,
                    endPoint: .bottom
                )
                .frame(height: 100)
            }
            .frame(height: Metrics.heroBackdropHeight)
            .clipped()
            .accessibilityHidden(true)
    }
}
