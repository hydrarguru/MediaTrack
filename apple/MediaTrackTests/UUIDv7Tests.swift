import Foundation
import Testing

@testable import MediaTrack

struct UUIDv7Tests {
    @Test
    func setsVersionAndVariant() {
        let uuid = UUID.v7()
        let bytes = uuid.uuid

        #expect(bytes.6 >> 4 == 7)
        #expect(bytes.8 & 0xC0 == 0x80)
    }

    @Test
    func embedsTheMillisecondTimestamp() {
        let date = Date(timeIntervalSince1970: 1_800_000_000.123)
        let bytes = UUID.v7(now: date).uuid

        let milliseconds =
            (UInt64(bytes.0) << 40)
            | (UInt64(bytes.1) << 32)
            | (UInt64(bytes.2) << 24)
            | (UInt64(bytes.3) << 16)
            | (UInt64(bytes.4) << 8)
            | UInt64(bytes.5)

        #expect(milliseconds == 1_800_000_000_123)
    }

    @Test
    func generatesDifferentIDs() {
        #expect(UUID.v7() != UUID.v7())
    }
}
