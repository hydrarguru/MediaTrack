import SwiftUI

struct RootView: View {
    @Environment(AppModel.self) private var app

    var body: some View {
        if let api = app.api {
            #if os(macOS)
                MacShellView(api: api)
            #else
                MainTabView(api: api)
            #endif
        } else {
            LoginView()
        }
    }
}
