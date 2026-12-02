import SwiftUI

struct TmdbAttribution: View {
    var body: some View {
        VStack(alignment: .leading, spacing: Metrics.space8) {
            Image("tmdb-logo")
                .resizable()
                .scaledToFit()
                .frame(height: 12)
                .accessibilityLabel("TMDB")
            Text(
                "This application uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB."
            )
            .font(TypeRamp.caption)
            .foregroundStyle(Palette.secondaryLabel)
            .fixedSize(horizontal: false, vertical: true)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

struct PoweredByGoogle: View {
    var body: some View {
        Image("powered-by-google")
            .resizable()
            .scaledToFit()
            .frame(height: 15)
            .accessibilityLabel("Powered by Google")
    }
}

struct GoogleBooksAttribution: View {
    var body: some View {
        VStack(alignment: .leading, spacing: Metrics.space8) {
            PoweredByGoogle()
            Text("Book data and cover images come from the Google Books API.")
                .font(TypeRamp.caption)
                .foregroundStyle(Palette.secondaryLabel)
                .fixedSize(horizontal: false, vertical: true)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

struct IgdbAttribution: View {
    var body: some View {
        Text("Game data comes from IGDB (igdb.com), a Twitch company.")
            .font(TypeRamp.caption)
            .foregroundStyle(Palette.secondaryLabel)
            .fixedSize(horizontal: false, vertical: true)
            .frame(maxWidth: .infinity, alignment: .leading)
    }
}
