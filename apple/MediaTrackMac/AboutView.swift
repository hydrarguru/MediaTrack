import SwiftUI

struct AboutView: View {
    var body: some View {
        VStack(spacing: Metrics.space12) {
            Image("mediatrack-icon")
                .resizable()
                .interpolation(.high)
                .frame(width: 96, height: 96)
                .accessibilityHidden(true)
            Text("MediaTrack")
                .font(TypeRamp.title2)
                .foregroundStyle(Palette.label)
            Text("Version \(version)")
                .font(TypeRamp.caption)
                .foregroundStyle(Palette.secondaryLabel)
            ScrollView {
                VStack(alignment: .leading, spacing: Metrics.space16) {
                    TmdbAttribution()
                    GoogleBooksAttribution()
                    IgdbAttribution()
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(.vertical, Metrics.space8)
            }
            .frame(height: 150)
            Text("Copyright (c) 2026 hydrarguru")
                .font(TypeRamp.caption)
                .foregroundStyle(Palette.secondaryLabel)
        }
        .padding(Metrics.space24)
        .frame(width: 360)
        .background(Palette.background)
    }

    private var version: String {
        Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "—"
    }
}
