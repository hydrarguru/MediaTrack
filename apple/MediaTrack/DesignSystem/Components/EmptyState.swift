import SwiftUI

struct EmptyState: View {
    let message: String

    var body: some View {
        Text(message)
            .font(TypeRamp.subheadline)
            .foregroundStyle(Palette.secondaryLabel)
            .multilineTextAlignment(.center)
            .fixedSize(horizontal: false, vertical: true)
            .frame(maxWidth: .infinity)
            .padding(.vertical, Metrics.space24)
    }
}
