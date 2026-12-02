import SwiftUI

@main
struct MediaTrackApp: App {
    @State private var app = AppModel()

    var body: some Scene {
        WindowGroup {
            RootView()
                .environment(app)
                .tint(Palette.accent)
                #if os(macOS)
                    .macWindowChrome()
                    .frame(minWidth: 860, minHeight: 560)
                #endif
        }
        #if os(macOS)
            .defaultSize(width: 1100, height: 760)
            .windowResizability(.contentMinSize)
        #endif
    }
}
