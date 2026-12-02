import SwiftUI

#if os(macOS)
    private struct AboutCommands: Commands {
        @Environment(\.openWindow) private var openWindow

        var body: some Commands {
            CommandGroup(replacing: .appInfo) {
                Button("About MediaTrack") {
                    openWindow(id: "about")
                }
            }
        }
    }
#endif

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
            .commands {
                AboutCommands()
            }
        #endif

        #if os(macOS)
            Window("About MediaTrack", id: "about") {
                AboutView()
            }
            .windowStyle(.hiddenTitleBar)
            .windowResizability(.contentSize)
        #endif
    }
}
