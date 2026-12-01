import SwiftUI

struct GroupedCard<Content: View>: View {
    private let content: Content

    init(@ViewBuilder content: () -> Content) {
        self.content = content()
    }

    var body: some View {
        content
            .background(
                RoundedRectangle(cornerRadius: Metrics.radiusCell, style: .continuous)
                    .fill(Palette.secondaryGroupedBackground)
            )
    }
}
