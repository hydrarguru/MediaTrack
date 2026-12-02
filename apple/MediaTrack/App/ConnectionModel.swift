import Foundation
import Observation

@MainActor
@Observable
final class ConnectionModel {
    enum State: Equatable {
        case checking
        case connected
        case unreachable
    }

    private(set) var state: State = .checking

    var label: String {
        switch state {
        case .connected: return "Connected"
        case .unreachable: return "API unavailable"
        case .checking: return "Checking…"
        }
    }

    nonisolated init() {}

    func refresh(api: any MediaTrackAPI) async {
        do {
            state = try await api.checkHealth() ? .connected : .unreachable
        } catch is CancellationError {
            return
        } catch {
            state = .unreachable
        }
    }

    func poll(api: any MediaTrackAPI, interval: Duration) async {
        await refresh(api: api)
        while !Task.isCancelled {
            do {
                try await Task.sleep(for: interval)
            } catch {
                return
            }
            await refresh(api: api)
        }
    }
}
