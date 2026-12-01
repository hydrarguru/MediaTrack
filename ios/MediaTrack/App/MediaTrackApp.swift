import SwiftUI

@main
struct MediaTrackApp: App {
    @State private var app = AppModel()

    var body: some Scene {
        WindowGroup {
            RootView()
                .environment(app)
                .tint(Palette.accent)
        }
    }
}
