import SwiftUI
import UIKit

enum Palette {
    // Values are RRGGBBAA.
    static let background = adaptive(light: 0xFFFF_FFFF, dark: 0x0E0E_11FF)
    static let groupedBackground = adaptive(light: 0xFFFF_FFFF, dark: 0x0E0E_11FF)
    static let secondaryGroupedBackground = adaptive(light: 0xF5F5_F7FF, dark: 0x1A1A_1FFF)
    static let label = adaptive(light: 0x1111_14FF, dark: 0xF2EF_E9FF)
    static let secondaryLabel = adaptive(light: 0x5B5B_66FF, dark: 0xA8A4_A0FF)
    static let separator = adaptive(light: 0xECEC_F0FF, dark: 0x2626_2CFF)
    static let accent = adaptive(light: 0x1111_14FF, dark: 0xFFB3_6BFF)
    static let accentText = adaptive(light: 0xB24A_00FF, dark: 0xFFB3_6BFF)
    static let onAccent = adaptive(light: 0xFFFF_FFFF, dark: 0x1A12_08FF)
    static let destructive = adaptive(light: 0xC400_1AFF, dark: 0xFF45_3AFF)
    static let destructiveText = adaptive(light: 0xC400_1AFF, dark: 0xFF69_61FF)
    static let fill = adaptive(light: 0xEFEF_F2FF, dark: 0x2A2A_30FF)
    static let tabBarBackground = adaptive(light: 0xFFFF_FFEB, dark: 0x1E1E_24EB)
    static let tabBarSelected = adaptive(light: 0xF6EC_E3FF, dark: 0xFFB3_6B29)
    static let tabBarEdge = adaptive(light: 0x0000_000F, dark: 0xFFFF_FF14)

    private static func adaptive(light: UInt32, dark: UInt32) -> Color {
        Color(
            uiColor: UIColor { traits in
                UIColor(hex: traits.userInterfaceStyle == .dark ? dark : light)
            }
        )
    }
}

extension UIColor {
    convenience init(hex: UInt32) {
        self.init(
            red: CGFloat((hex >> 24) & 0xFF) / 255,
            green: CGFloat((hex >> 16) & 0xFF) / 255,
            blue: CGFloat((hex >> 8) & 0xFF) / 255,
            alpha: CGFloat(hex & 0xFF) / 255
        )
    }
}
