import Foundation

extension UUID {
    static func v7(now: Date = Date()) -> UUID {
        let milliseconds = UInt64(max(0, now.timeIntervalSince1970) * 1000)
        var bytes: uuid_t = (0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)

        withUnsafeMutableBytes(of: &bytes) { raw in
            let buffer = raw.bindMemory(to: UInt8.self)
            for index in buffer.indices {
                buffer[index] = UInt8.random(in: 0...255)
            }
            buffer[0] = UInt8((milliseconds >> 40) & 0xFF)
            buffer[1] = UInt8((milliseconds >> 32) & 0xFF)
            buffer[2] = UInt8((milliseconds >> 24) & 0xFF)
            buffer[3] = UInt8((milliseconds >> 16) & 0xFF)
            buffer[4] = UInt8((milliseconds >> 8) & 0xFF)
            buffer[5] = UInt8(milliseconds & 0xFF)
            buffer[6] = (buffer[6] & 0x0F) | 0x70
            buffer[8] = (buffer[8] & 0x3F) | 0x80
        }

        return UUID(uuid: bytes)
    }
}
