import Foundation
import Observation

@MainActor
@Observable
final class AppModel {
    private(set) var api: APIClient?

    nonisolated init() {}

    func logIn(baseURL: URL, email: String, password: String) async throws {
        let client = try await APIClient.logIn(
            baseURL: baseURL,
            email: email,
            password: password
        )
        api = client
        SettingsStore.baseURL = baseURL
    }

    func register(baseURL: URL, email: String, password: String) async throws {
        try await APIClient.register(baseURL: baseURL, email: email, password: password)
        try await logIn(baseURL: baseURL, email: email, password: password)
    }

    func logOut() {
        api = nil
    }
}
