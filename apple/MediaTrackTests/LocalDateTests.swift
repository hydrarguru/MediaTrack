import Foundation
import Testing

@testable import MediaTrack

struct LocalDateTests {
    @Test
    func decodesISODate() throws {
        let date = try JSONDecoder().decode(LocalDate.self, from: Data(#""2026-12-01""#.utf8))

        #expect(date == LocalDate(year: 2026, month: 12, day: 1))
    }

    @Test
    func rejectsImpossibleCalendarDates() {
        #expect(LocalDate(year: 2026, month: 2, day: 29) == nil)
        #expect(LocalDate(year: 2026, month: 4, day: 31) == nil)
        #expect(LocalDate(year: 2026, month: 13, day: 1) == nil)
    }

    @Test
    func acceptsLeapDay() {
        #expect(LocalDate(year: 2024, month: 2, day: 29) != nil)
    }

    @Test
    func acceptsOnlyFourDashTwoDashTwoText() {
        #expect(LocalDate(iso: "2026-12-1") == nil)
        #expect(LocalDate(iso: "12/01/2026") == nil)
        #expect(LocalDate(iso: "2026-12-01T00:00:00") == nil)
    }

    @Test
    func roundTripsThroughJSON() throws {
        let original = try #require(LocalDate(iso: "2026-11-30"))
        let data = try JSONEncoder().encode(original)

        #expect(String(decoding: data, as: UTF8.self) == #""2026-11-30""#)
        #expect(try JSONDecoder().decode(LocalDate.self, from: data) == original)
    }

    @Test
    func ordersChronologically() throws {
        let first = try #require(LocalDate(iso: "2026-01-31"))
        let second = try #require(LocalDate(iso: "2026-02-01"))

        #expect(first < second)
    }

    @Test
    func invalidJSONValueThrows() {
        #expect(throws: DecodingError.self) {
            try JSONDecoder().decode(LocalDate.self, from: Data(#""2026-02-30""#.utf8))
        }
    }
}
