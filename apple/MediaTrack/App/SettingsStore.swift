import Foundation

enum SettingsStore {
    private enum Key {
        static let baseURL = "apiBaseURL"
    }

    static var baseURL: URL {
        get {
            guard
                let text = UserDefaults.standard.string(forKey: Key.baseURL),
                let url = URL(string: text)
            else {
                return URL(string: "http://localhost:5180/")!
            }
            return url
        }
        set {
            UserDefaults.standard.set(newValue.absoluteString, forKey: Key.baseURL)
        }
    }
}
