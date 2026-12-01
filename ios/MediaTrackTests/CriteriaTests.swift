import Foundation
import Testing

@testable import MediaTrack

struct CriteriaTests {
    @Test
    func presetsMatchTheAvaloniaClient() {
        #expect(
            Criteria.forMediaType(.movie).map(\.key)
                == ["story", "acting", "visuals", "soundtrack", "rewatchability"]
        )
        #expect(
            Criteria.forMediaType(.tvShow).map(\.key)
                == ["story", "acting", "visuals", "consistency", "rewatchability"]
        )
        #expect(
            Criteria.forMediaType(.book).map(\.key)
                == ["story", "characters", "writing", "pacing", "rereadability"]
        )
        #expect(
            Criteria.forMediaType(.game).map(\.key)
                == ["gameplay", "story", "visuals", "soundtrack", "replayability"]
        )
    }

    @Test
    func everyPresetHasFiveUniqueCriteria() {
        for type in MediaType.allCases {
            let criteria = Criteria.forMediaType(type)

            #expect(criteria.count == 5)
            #expect(Set(criteria.map(\.key)).count == 5)
        }
    }

    @Test
    func overallStarsIsNilWithoutScores() {
        #expect(Criteria.overallStars(from: [:]) == nil)
    }

    @Test
    func overallStarsAveragesAndRoundsLikeTheApi() {
        #expect(Criteria.overallStars(from: ["story": 7, "acting": 8]) == 3.8)
        #expect(Criteria.overallStars(from: ["story": 10]) == 5)
        #expect(Criteria.overallStars(from: ["story": 6, "acting": 7]) == 3.2)
    }

    @Test
    func halfStarTextDropsTrailingZero() {
        #expect(LogEntry.starsText(forHalfStars: 7) == "3.5")
        #expect(LogEntry.starsText(forHalfStars: 8) == "4")
        #expect(LogEntry.starsText(forHalfStars: 1) == "0.5")
    }

    @Test
    func spoilerReviewsAreHiddenInPreviews() {
        let review = "The twist is that it was a dream."
        let log = LogEntry(
            id: UUID(),
            libraryEntryId: UUID(),
            startedOn: nil,
            finishedOn: nil,
            scores: [:],
            overallStars: nil,
            review: review,
            containsSpoilers: true,
            updatedAt: Date()
        )

        #expect(log.reviewPreview == "Review hidden: contains spoilers")
    }
}
