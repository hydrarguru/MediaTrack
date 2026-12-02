import Foundation

enum APIError: LocalizedError, Equatable, Sendable {
    case unreachable(URL)
    case unauthorized
    case server(status: Int, message: String?)
    case invalidResponse

    var errorDescription: String? {
        switch self {
        case .unreachable(let url):
            return "Can't reach the API at \(url.absoluteString)."
        case .unauthorized:
            return "Wrong email or password, or your session has expired."
        case .server(let status, let message):
            return message ?? "The API returned \(status)."
        case .invalidResponse:
            return "The API returned an unexpected response."
        }
    }
}

struct ProblemDetails: Decodable, Sendable {
    let title: String?
    let errors: [String: [String]]?

    var firstMessage: String? {
        errors?.values.compactMap(\.first).first ?? title
    }
}
