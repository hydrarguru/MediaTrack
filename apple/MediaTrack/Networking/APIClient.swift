import Foundation

actor APIClient: MediaTrackAPI {
    private let baseURL: URL
    private let token: String
    private let session: URLSession
    private let decoder = JSONDecoder.mediaTrack()
    private let encoder = JSONEncoder()

    init(baseURL: URL, token: String, session: URLSession = .shared) {
        self.baseURL = baseURL
        self.token = token
        self.session = session
    }

    static func logIn(
        baseURL: URL,
        email: String,
        password: String,
        session: URLSession = .shared
    ) async throws -> APIClient {
        let request = try jsonRequest(
            baseURL: baseURL,
            path: "api/auth/login",
            method: "POST",
            body: Credentials(email: email, password: password)
        )
        let data = try await perform(request, baseURL: baseURL, session: session)
        guard let response = try? JSONDecoder().decode(TokenResponse.self, from: data) else {
            throw APIError.invalidResponse
        }
        return APIClient(baseURL: baseURL, token: response.accessToken, session: session)
    }

    static func register(
        baseURL: URL,
        email: String,
        password: String,
        session: URLSession = .shared
    ) async throws {
        let request = try jsonRequest(
            baseURL: baseURL,
            path: "api/auth/register",
            method: "POST",
            body: Credentials(email: email, password: password)
        )
        _ = try await perform(request, baseURL: baseURL, session: session)
    }

    func checkHealth() async throws -> Bool {
        var request = URLRequest(url: try makeURL(path: "health"))
        request.httpMethod = "GET"
        request.timeoutInterval = 5
        request.setValue("application/json", forHTTPHeaderField: "Accept")
        do {
            let (_, response) = try await session.data(for: request)
            guard let http = response as? HTTPURLResponse else { return false }
            return (200..<300).contains(http.statusCode)
        } catch let error as URLError where error.code == .cancelled {
            throw CancellationError()
        } catch {
            throw APIError.unreachable(baseURL)
        }
    }

    func home() async throws -> HomeResponse {
        try await get("api/home")
    }

    func library(type: MediaType) async throws -> [LibraryEntry] {
        try await get(
            "api/library",
            query: [URLQueryItem(name: "type", value: type.rawValue)]
        )
    }

    func search(type: MediaType, query: String) async throws -> [CatalogItem] {
        try await get(
            "api/catalog/\(type.catalogPath)",
            query: [URLQueryItem(name: "query", value: query)]
        )
    }

    func logs(for entryID: UUID) async throws -> [LogEntry] {
        try await get("api/library/\(entryID.uuidString)/logs")
    }

    func add(_ request: AddToLibraryRequest) async throws -> LibraryEntry {
        var urlRequest = URLRequest(url: try makeURL(path: "api/library"))
        urlRequest.httpMethod = "POST"
        urlRequest.setValue("Bearer \(token)", forHTTPHeaderField: "Authorization")
        urlRequest.setValue("application/json", forHTTPHeaderField: "Content-Type")
        urlRequest.setValue("application/json", forHTTPHeaderField: "Accept")
        urlRequest.httpBody = try encoder.encode(request)

        let data = try await Self.perform(urlRequest, baseURL: baseURL, session: session)
        guard let entry = try? decoder.decode(LibraryEntry.self, from: data) else {
            throw APIError.invalidResponse
        }
        return entry
    }

    private func get<T: Decodable>(_ path: String, query: [URLQueryItem] = []) async throws -> T {
        var request = URLRequest(url: try makeURL(path: path, query: query))
        request.httpMethod = "GET"
        request.setValue("Bearer \(token)", forHTTPHeaderField: "Authorization")
        request.setValue("application/json", forHTTPHeaderField: "Accept")

        let data = try await Self.perform(request, baseURL: baseURL, session: session)
        guard let value = try? decoder.decode(T.self, from: data) else {
            throw APIError.invalidResponse
        }
        return value
    }

    private func makeURL(path: String, query: [URLQueryItem] = []) throws -> URL {
        var components = URLComponents(
            url: baseURL.appendingPathComponent(path),
            resolvingAgainstBaseURL: false
        )
        if !query.isEmpty {
            components?.queryItems = query
        }
        guard let url = components?.url else { throw APIError.invalidResponse }
        return url
    }

    private static func jsonRequest<Body: Encodable>(
        baseURL: URL,
        path: String,
        method: String,
        body: Body
    ) throws -> URLRequest {
        var request = URLRequest(url: baseURL.appendingPathComponent(path))
        request.httpMethod = method
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.setValue("application/json", forHTTPHeaderField: "Accept")
        request.httpBody = try JSONEncoder().encode(body)
        return request
    }

    private static func perform(
        _ request: URLRequest,
        baseURL: URL,
        session: URLSession
    ) async throws -> Data {
        do {
            let (data, response) = try await session.data(for: request)
            guard let http = response as? HTTPURLResponse else {
                throw APIError.invalidResponse
            }
            guard (200..<300).contains(http.statusCode) else {
                if http.statusCode == 401 {
                    throw APIError.unauthorized
                }
                let problem = try? JSONDecoder().decode(ProblemDetails.self, from: data)
                throw APIError.server(status: http.statusCode, message: problem?.firstMessage)
            }
            return data
        } catch let error as URLError where error.code == .cancelled {
            throw CancellationError()
        } catch let error as APIError {
            throw error
        } catch {
            throw APIError.unreachable(baseURL)
        }
    }
}

private struct Credentials: Encodable {
    let email: String
    let password: String
}

private struct TokenResponse: Decodable {
    let accessToken: String
}
