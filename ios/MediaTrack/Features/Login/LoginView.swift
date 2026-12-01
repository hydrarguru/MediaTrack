import SwiftUI

struct LoginView: View {
    @Environment(AppModel.self) private var app

    @State private var apiAddress = SettingsStore.baseURL.absoluteString
    @State private var email = ""
    @State private var password = ""
    @State private var errorMessage: String?
    @State private var isBusy = false

    var body: some View {
        NavigationStack {
            Form {
                Section {
                    TextField("API address", text: $apiAddress)
                        .keyboardType(.URL)
                        .textContentType(.URL)
                        .textInputAutocapitalization(.never)
                        .autocorrectionDisabled()
                } header: {
                    Text("Server")
                } footer: {
                    Text(
                        "The simulator reaches a local API at http://localhost:5180. On a phone, use your Mac's address on the same Wi-Fi."
                    )
                }

                Section("Account") {
                    TextField("Email", text: $email)
                        .keyboardType(.emailAddress)
                        .textContentType(.username)
                        .textInputAutocapitalization(.never)
                        .autocorrectionDisabled()
                    SecureField("Password", text: $password)
                        .textContentType(.password)
                        .submitLabel(.go)
                        .onSubmit {
                            Task { await logIn() }
                        }
                }

                if let errorMessage {
                    Section {
                        ErrorBanner(message: errorMessage)
                    }
                }

                Section {
                    Button {
                        Task { await logIn() }
                    } label: {
                        HStack(spacing: Metrics.space8) {
                            Spacer()
                            if isBusy {
                                ProgressView()
                            }
                            Text("Log in")
                            Spacer()
                        }
                    }
                    .buttonStyle(.borderedProminent)
                    .controlSize(.large)
                    .disabled(!canSubmit)

                    Button("Create account") {
                        Task { await createAccount() }
                    }
                    .buttonStyle(.borderless)
                    .disabled(!canSubmit)
                }
            }
            .navigationTitle("MediaTrack")
            .scrollContentBackground(.hidden)
            .background(Palette.groupedBackground)
        }
    }

    private var canSubmit: Bool {
        !isBusy
            && !email.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
            && !password.isEmpty
    }

    private var normalizedBaseURL: URL? {
        var text = apiAddress.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !text.isEmpty else { return nil }
        if !text.hasSuffix("/") {
            text.append("/")
        }
        guard
            let url = URL(string: text),
            let scheme = url.scheme?.lowercased(),
            scheme == "http" || scheme == "https",
            url.host != nil
        else { return nil }
        return url
    }

    private func logIn() async {
        guard let baseURL = normalizedBaseURL else {
            errorMessage = "Enter the API address, for example http://localhost:5180."
            return
        }
        errorMessage = nil
        isBusy = true
        defer { isBusy = false }
        do {
            try await app.logIn(baseURL: baseURL, email: email, password: password)
        } catch is CancellationError {
            return
        } catch {
            errorMessage = error.localizedDescription
        }
    }

    private func createAccount() async {
        guard let baseURL = normalizedBaseURL else {
            errorMessage = "Enter the API address, for example http://localhost:5180."
            return
        }
        errorMessage = nil
        isBusy = true
        defer { isBusy = false }
        do {
            try await app.register(baseURL: baseURL, email: email, password: password)
        } catch is CancellationError {
            return
        } catch {
            errorMessage = error.localizedDescription
        }
    }
}
