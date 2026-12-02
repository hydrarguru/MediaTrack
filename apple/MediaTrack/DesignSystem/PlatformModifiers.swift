import SwiftUI

enum PhoneTextEntry {
    case url
    case email
    case password
}

extension View {
    @ViewBuilder
    func phoneTextEntry(_ entry: PhoneTextEntry) -> some View {
        #if os(iOS)
            switch entry {
            case .url:
                keyboardType(.URL)
                    .textContentType(.URL)
                    .textInputAutocapitalization(.never)
            case .email:
                keyboardType(.emailAddress)
                    .textContentType(.username)
                    .textInputAutocapitalization(.never)
            case .password:
                textContentType(.password)
            }
        #else
            self
        #endif
    }

    @ViewBuilder
    func groupedListStyle() -> some View {
        #if os(iOS)
            listStyle(.insetGrouped)
        #else
            listStyle(.inset)
        #endif
    }

    @ViewBuilder
    func inlineNavigationBar() -> some View {
        #if os(iOS)
            navigationBarTitleDisplayMode(.inline)
                .toolbarColorScheme(.dark, for: .navigationBar)
        #else
            self
        #endif
    }

    @ViewBuilder
    func heroToolbarBackground(hidden: Bool) -> some View {
        #if os(iOS)
            toolbarBackground(hidden ? .hidden : .automatic, for: .navigationBar)
        #else
            self
        #endif
    }
}
