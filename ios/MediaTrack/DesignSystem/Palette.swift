import SwiftUI
import UIKit

enum Palette {
    static let background = adaptive(light: 0xFFFFFF, dark: 0x000000)
    static let groupedBackground = adaptive(light: 0xF2F2F7, dark: 0x000000)
    static let secondaryGroupedBackground = adaptive(light: 0xFFFFFF, dark: 0x1C1C1E)
    static let label = adaptive(light: 0x000000, dark: 0xFFFFFF)
    static let secondaryLabel = adaptive(light: 0xBF3C3C43, dark: 0x99EBEBF5)
    static let separator = adaptive(light: 0x4A3C3C43, dark: 0x99545458)
    static let accent = adaptive(light: 0x0066CC, dark: 0x0066CC)
    static let accentText = adaptive(light: 0x0060C0, dark: 0x409CFF)
    static let onAccent = Color.white
    static let destructive = adaptive(light: 0xFF3B30, dark: 0xFF453A)
    static let destructiveText = adaptive(light: 0xD70015, dark: 0xFF6961)
    static let fill = adaptive(light: 0x1F787880, dark: 0x3D787880)

    private static func adaptive(light: UInt32, dark: UInt32) -> Color {
        Color(
            uiColor: UIColor { traits in
                UIColor(hex: traits.userInterfaceStyle == .dark ? dark : light)
            }
        )
    }
}

extension UIColor {
    fileprivate convenience init(hex: UInt32) {
        self.init(
            red: CGFloat((hex >> 24) & 0xFF) / 255,
            green: CGFloat((hex >> 16) & 0xFF) / 255,
            blue: CGFloat((hex >> 8) & 0xFF) / 255,
            alpha: CGFloat(hex & 0xFF) / 255
        )
    }
}
