import SwiftUI

struct RootView: View {
    @Environment(AppModel.self) private var app

    var body: some View {
        if let api = app.api {
            MainTabView(api: api)
        } else {
            LoginView()
        }
    }
}
