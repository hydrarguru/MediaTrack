import SwiftUI

#if os(iOS)

    struct PillTabBar: View {
        @Binding var selection: Destination
        let onReselect: (Destination) -> Void

        private let tabs: [(Destination, String, String)] = [
            (.home, "Home", "house"),
            (.library, "Library", "books.vertical"),
            (.search, "Search", "magnifyingglass"),
        ]

        var body: some View {
            HStack(spacing: 2) {
                ForEach(tabs, id: \.0) { destination, title, icon in
                    tabButton(destination, title: title, icon: icon)
                }
            }
            .padding(5)
            .frame(minHeight: Metrics.tabBarHeight)
            .dynamicTypeSize(...DynamicTypeSize.xxLarge)
            .background(Palette.tabBarBackground, in: Capsule())
            .overlay(Capsule().strokeBorder(Palette.tabBarEdge, lineWidth: 1))
            .shadow(color: .black.opacity(0.22), radius: 12, y: 8)
        }

        private func tabButton(_ destination: Destination, title: String, icon: String) -> some View
        {
            let isSelected = destination == selection
            return Button {
                if isSelected {
                    onReselect(destination)
                } else {
                    selection = destination
                }
            } label: {
                VStack(spacing: 2) {
                    Image(systemName: icon)
                        .font(.callout.weight(.semibold))
                    Text(title)
                        .font(TypeRamp.caption.weight(.semibold))
                }
                .frame(minWidth: 70, minHeight: Metrics.minHitTarget)
                .padding(.horizontal, Metrics.space4)
                .foregroundStyle(isSelected ? Palette.accentText : Palette.secondaryLabel)
                .background {
                    if isSelected {
                        Capsule().fill(Palette.tabBarSelected)
                    }
                }
                .contentShape(Capsule())
            }
            .buttonStyle(.plain)
            .accessibilityLabel(title)
            .accessibilityShowsLargeContentViewer()
            .accessibilityAddTraits(isSelected ? [.isSelected, .isButton] : .isButton)
        }
    }

#endif
