import SwiftUI

enum TypeRamp {
    static let largeTitle = Font.largeTitle.weight(.heavy)
    static let title2 = Font.title2.weight(.heavy)
    static let title3 = Font.title3.weight(.bold)
    static let headline = Font.headline
    static let body = Font.body
    static let subheadline = Font.subheadline
    static let footnote = Font.footnote
    static let caption = Font.caption
    static let eyebrow = Font.caption.weight(.bold)
}

extension Text {
    func eyebrow() -> some View {
        font(TypeRamp.eyebrow)
            .textCase(.uppercase)
            .tracking(1.44)
            .foregroundStyle(Palette.accentText)
    }
}
