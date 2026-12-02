import SwiftUI

struct ErrorBanner: View {
    let message: String

    var body: some View {
        HStack(alignment: .firstTextBaseline, spacing: Metrics.space8) {
            Image(systemName: "exclamationmark.triangle.fill")
                .foregroundStyle(Palette.destructive)
                .accessibilityHidden(true)
            Text(message)
                .font(TypeRamp.subheadline)
                .foregroundStyle(Palette.destructiveText)
                .fixedSize(horizontal: false, vertical: true)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(Metrics.space12)
        .background(
            RoundedRectangle(cornerRadius: Metrics.radiusCell, style: .continuous)
                .fill(Palette.destructive.opacity(0.12))
        )
        .accessibilityElement(children: .combine)
        .accessibilityAddTraits(.isStaticText)
    }
}
