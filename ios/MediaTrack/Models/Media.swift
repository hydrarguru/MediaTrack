import Foundation

enum MediaType: String, Codable, CaseIterable, Identifiable, Sendable {
    case movie = "Movie"
    case tvShow = "TvShow"
    case book = "Book"
    case game = "Game"

    var id: String { rawValue }

    var pluralTitle: String {
        switch self {
        case .movie: return "Movies"
        case .tvShow: return "TV"
        case .book: return "Books"
        case .game: return "Games"
        }
    }

    var heroEyebrow: String {
        switch self {
        case .movie, .tvShow: return "CONTINUE WATCHING"
        case .book: return "CONTINUE READING"
        case .game: return "CONTINUE PLAYING"
        }
    }

    var singularTitle: String {
        switch self {
        case .movie: return "Movie"
        case .tvShow: return "TV show"
        case .book: return "Book"
        case .game: return "Game"
        }
    }

    var catalogPath: String {
        switch self {
        case .movie: return "movies"
        case .tvShow: return "tv"
        case .book: return "books"
        case .game: return "games"
        }
    }
}

enum CatalogSource: String, Codable, Sendable {
    case tmdb = "Tmdb"
    case igdb = "Igdb"
    case googleBooks = "GoogleBooks"
}

struct CatalogItem: Codable, Identifiable, Hashable, Sendable {
    let source: CatalogSource
    let externalId: String
    let type: MediaType
    let title: String
    let year: Int?
    let coverUrl: URL?
    let overview: String?
    let creator: String?

    var id: String {
        "\(source.rawValue):\(externalId)"
    }

    var byline: String? {
        creator.map { "by \($0)" }
    }
}

extension CatalogItem {
    var eyebrow: String {
        let label = year.map { "\(type.singularTitle) · \($0)" } ?? type.singularTitle
        return label.uppercased()
    }
}
