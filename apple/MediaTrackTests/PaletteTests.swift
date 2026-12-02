import SwiftUI
import Testing
import UIKit

@testable import MediaTrack

struct PaletteTests {
    @Test
    func hexReadsRedGreenBlueAlpha() {
        var red: CGFloat = 0
        var green: CGFloat = 0
        var blue: CGFloat = 0
        var alpha: CGFloat = 0

        UIColor(hex: 0x0E0E_11FF).getRed(&red, green: &green, blue: &blue, alpha: &alpha)

        #expect(red == 0x0E / 255.0)
        #expect(green == 0x0E / 255.0)
        #expect(blue == 0x11 / 255.0)
        #expect(alpha == 1)
    }

    @Test(arguments: [
        (UIUserInterfaceStyle.dark, UInt32(0x0E0E_11FF)),
        (UIUserInterfaceStyle.light, UInt32(0xFFFF_FFFF)),
    ])
    func backgroundResolvesPerMode(style: UIUserInterfaceStyle, expected: UInt32) {
        let resolved = UIColor(Palette.background)
            .resolvedColor(with: UITraitCollection(userInterfaceStyle: style))

        #expect(resolved == UIColor(hex: expected))
    }

    @Test(arguments: [
        (UIUserInterfaceStyle.dark, UInt32(0xFFB3_6BFF)),
        (UIUserInterfaceStyle.light, UInt32(0xB24A_00FF)),
    ])
    func accentTextMatchesCinemaSpec(style: UIUserInterfaceStyle, expected: UInt32) {
        let resolved = UIColor(Palette.accentText)
            .resolvedColor(with: UITraitCollection(userInterfaceStyle: style))

        #expect(resolved == UIColor(hex: expected))
    }

    @Test(arguments: [
        (UIUserInterfaceStyle.dark, UInt32(0x34C7_59FF)),
        (UIUserInterfaceStyle.light, UInt32(0x1B7F_3BFF)),
    ])
    func statusOnlineResolvesPerMode(style: UIUserInterfaceStyle, expected: UInt32) {
        let resolved = UIColor(Palette.statusOnline)
            .resolvedColor(with: UITraitCollection(userInterfaceStyle: style))

        #expect(resolved == UIColor(hex: expected))
    }

    @Test
    func progressCardColorsExist() {
        let dark = UITraitCollection(userInterfaceStyle: .dark)

        #expect(
            UIColor(Palette.progressCardScrim).resolvedColor(with: dark)
                == UIColor(hex: 0x0000_00B3)
        )
        #expect(
            UIColor(Palette.progressCardForeground).resolvedColor(with: dark)
                == UIColor(hex: 0xFFFF_FFFF)
        )
    }

    @Test
    func tabBarColorsExist() {
        let dark = UITraitCollection(userInterfaceStyle: .dark)

        #expect(
            UIColor(Palette.tabBarBackground).resolvedColor(with: dark)
                == UIColor(hex: 0x1E1E_24EB)
        )
        #expect(
            UIColor(Palette.tabBarSelected).resolvedColor(with: dark) == UIColor(hex: 0xFFB3_6B29)
        )
        #expect(
            UIColor(Palette.tabBarEdge).resolvedColor(with: dark) == UIColor(hex: 0xFFFF_FF14)
        )
    }
}
