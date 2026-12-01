import SwiftUI

struct ItemDetailView: View {
    let api: APIClient
    let entry: LibraryEntry

    @State private var model: ItemDetailModel

    init(api: APIClient, entry: LibraryEntry) {
        self.api = api
        self.entry = entry
        _model = State(initialValue: ItemDetailModel(status: entry.status))
    }

    var body: some View {
        List {
            Section {
                header
            }
            .listRowInsets(EdgeInsets())

            if let errorMessage = model.errorMessage {
                Section {
                    ErrorBanner(message: errorMessage)
                }
            }

            Section {
                Picker("Status", selection: statusBinding) {
                    ForEach(LibraryStatus.allCases) { status in
                        Text(status.label).tag(status)
                    }
                }
                .pickerStyle(.menu)
            }

            Section("Logs") {
                if model.isLoading && model.logs.isEmpty {
                    ProgressView()
                        .frame(maxWidth: .infinity)
                } else if model.logs.isEmpty {
                    EmptyState(message: "No logs yet.")
                } else {
                    ForEach(model.logs) { log in
                        LogCard(log: log, type: entry.item.type)
                    }
                }
            }
        }
        .listStyle(.insetGrouped)
        .scrollContentBackground(.hidden)
        .background(alignment: .top) {
            HeroBackdrop(url: entry.item.coverUrl)
                .ignoresSafeArea(edges: .top)
        }
        .background(Palette.groupedBackground)
        .navigationTitle("")
        .navigationBarTitleDisplayMode(.inline)
        .toolbarBackground(.hidden, for: .navigationBar)
        .task {
            await model.load(api: api, entry: entry)
        }
    }

    // The header row is opaque, so its text never sits on the fading cover behind the list.
    private var header: some View {
        VStack(alignment: .leading, spacing: Metrics.space12) {
            titleBlock
            if let overview = entry.item.overview, !overview.isEmpty {
                Text(overview)
                    .font(TypeRamp.footnote)
                    .foregroundStyle(Palette.secondaryLabel)
                    .fixedSize(horizontal: false, vertical: true)
            }
        }
        .padding(Metrics.space16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.background)
        .padding(.top, Metrics.heroBackdropHeight - Metrics.space32 * 2)
        .listRowBackground(Color.clear)
    }

    private var titleBlock: some View {
        HStack(alignment: .bottom, spacing: Metrics.space16) {
            CoverImage(url: entry.item.coverUrl)
                .frame(width: 80)

            VStack(alignment: .leading, spacing: Metrics.space4) {
                Text(entry.item.eyebrow).eyebrow()
                Text(entry.item.title)
                    .font(TypeRamp.title2)
                    .foregroundStyle(Palette.label)
                    .fixedSize(horizontal: false, vertical: true)
                if let creator = entry.item.creator {
                    Text(creator)
                        .font(TypeRamp.subheadline)
                        .foregroundStyle(Palette.secondaryLabel)
                }
            }
        }
    }

    private var statusBinding: Binding<LibraryStatus> {
        Binding(
            get: { model.status },
            set: { newStatus in
                Task {
                    await model.setStatus(newStatus, api: api, entry: entry)
                }
            }
        )
    }
}

private struct LogCard: View {
    let log: LogEntry
    let type: MediaType

    @State private var isSpoilerRevealed = false

    var body: some View {
        VStack(alignment: .leading, spacing: Metrics.space8) {
            HStack(alignment: .firstTextBaseline, spacing: Metrics.space8) {
                Text(log.datesSummary)
                    .font(TypeRamp.headline)
                    .foregroundStyle(Palette.label)
                Spacer(minLength: 0)
                if let overallStars = log.overallStars {
                    Text("★ \(LogEntry.starsText(forStars: overallStars))")
                        .font(TypeRamp.footnote)
                        .foregroundStyle(Palette.secondaryLabel)
                }
            }

            if !scoresSummary.isEmpty {
                Text(scoresSummary)
                    .font(TypeRamp.footnote)
                    .foregroundStyle(Palette.secondaryLabel)
            }

            if let review = log.review {
                if log.containsSpoilers && !isSpoilerRevealed {
                    Button("Show review (contains spoilers)") {
                        isSpoilerRevealed = true
                    }
                    .buttonStyle(.plain)
                    .font(TypeRamp.subheadline)
                    .foregroundStyle(Palette.accentText)
                    .frame(minHeight: Metrics.minHitTarget, alignment: .leading)
                    .contentShape(Rectangle())
                } else {
                    ReviewText(review: review)
                }
            }
        }
        .padding(.vertical, Metrics.space4)
    }

    private var scoresSummary: String {
        log.scoresSummary(for: type)
    }
}

private struct ReviewText: View {
    let review: String

    var body: some View {
        if let attributed = try? AttributedString(markdown: review) {
            Text(attributed)
                .font(TypeRamp.body)
                .foregroundStyle(Palette.label)
        } else {
            Text(review)
                .font(TypeRamp.body)
                .foregroundStyle(Palette.label)
        }
    }
}
