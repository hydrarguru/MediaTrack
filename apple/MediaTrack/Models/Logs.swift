import Foundation

struct LogEntry: Codable, Identifiable, Hashable, Sendable {
    let id: UUID
    let libraryEntryId: UUID
    let startedOn: LocalDate?
    let finishedOn: LocalDate?
    let scores: [String: Int]
    let overallStars: Double?
    let review: String?
    let containsSpoilers: Bool
    let updatedAt: Date

    var datesSummary: String {
        switch (startedOn, finishedOn) {
        case let (started?, finished?):
            return "\(started.displayValue) – \(finished.displayValue)"
        case (nil, let finished?):
            return "Finished \(finished.displayValue)"
        case let (started?, nil):
            return "Started \(started.displayValue)"
        case (nil, nil):
            return "No dates"
        }
    }

    var reviewPreview: String? {
        guard review != nil else { return nil }
        return containsSpoilers ? "Review hidden: contains spoilers" : review
    }

    func scoresSummary(for type: MediaType) -> String {
        Criteria.forMediaType(type)
            .compactMap { criterion in
                scores[criterion.key].map {
                    "\(criterion.label) \(Self.starsText(forHalfStars: $0))"
                }
            }
            .joined(separator: " · ")
    }

    static func starsText(forHalfStars halfStars: Int) -> String {
        let whole = halfStars / 2
        return halfStars.isMultiple(of: 2) ? "\(whole)" : "\(whole).5"
    }

    static func starsText(forStars stars: Double) -> String {
        stars.formatted(.number.precision(.fractionLength(0...1)))
    }
}
