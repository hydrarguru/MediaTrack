import Foundation

struct Criterion: Identifiable, Hashable, Sendable {
    let key: String
    let label: String

    var id: String { key }
}

enum Criteria {
    private static let story = Criterion(key: "story", label: "Story")
    private static let acting = Criterion(key: "acting", label: "Acting")
    private static let visuals = Criterion(key: "visuals", label: "Visuals")
    private static let soundtrack = Criterion(key: "soundtrack", label: "Soundtrack")
    private static let rewatchability = Criterion(key: "rewatchability", label: "Rewatchability")

    static func forMediaType(_ type: MediaType) -> [Criterion] {
        switch type {
        case .movie:
            return [
                story,
                acting,
                visuals,
                soundtrack,
                rewatchability,
            ]
        case .tvShow:
            return [
                story,
                acting,
                visuals,
                Criterion(key: "consistency", label: "Consistency"),
                rewatchability,
            ]
        case .book:
            return [
                story,
                Criterion(key: "characters", label: "Characters"),
                Criterion(key: "writing", label: "Writing"),
                Criterion(key: "pacing", label: "Pacing"),
                Criterion(key: "rereadability", label: "Rereadability"),
            ]
        case .game:
            return [
                Criterion(key: "gameplay", label: "Gameplay"),
                story,
                visuals,
                soundtrack,
                Criterion(key: "replayability", label: "Replayability"),
            ]
        }
    }

    static func overallStars(from scores: [String: Int]) -> Double? {
        guard !scores.isEmpty else { return nil }
        let average = Double(scores.values.reduce(0, +)) / Double(scores.count)
        let tenths = (average / 2 * 10).rounded(.toNearestOrEven)
        return tenths / 10
    }
}
