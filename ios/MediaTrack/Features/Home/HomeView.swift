import SwiftUI

struct HomeView: View {
    let api: APIClient

    @Environment(AppModel.self) private var app
    @State private var model = HomeModel()

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: Metrics.space24) {
                if let errorMessage = model.errorMessage {
                    ErrorBanner(message: errorMessage)
                }

                if let home = model.home {
                    inProgressSection(home.inProgress)
                    recentLogsSection(home.recentLogs)
                } else if model.isLoading {
                    ProgressView()
                        .frame(maxWidth: .infinity)
                        .padding(.top, Metrics.space32)
                }

                TmdbAttribution()
                    .padding(.top, Metrics.space8)
            }
            .padding(.horizontal, Metrics.screenMargin)
            .padding(.vertical, Metrics.space16)
        }
        .background(Palette.groupedBackground)
        .navigationTitle("Home")
        .refreshable {
            await model.load(api: api)
        }
        .task {
            await model.load(api: api)
        }
        .toolbar {
            ToolbarItem(placement: .topBarTrailing) {
                Menu {
                    Button("Sign out", role: .destructive) {
                        app.logOut()
                    }
                } label: {
                    Image(systemName: "person.crop.circle")
                }
                .accessibilityLabel("Account")
            }
        }
    }

    private func inProgressSection(_ entries: [LibraryEntry]) -> some View {
        VStack(alignment: .leading, spacing: Metrics.space12) {
            SectionHeader(title: "In progress")
            if entries.isEmpty {
                EmptyState(
                    message:
                        "Nothing in progress. Set an item's status to In progress to see it here."
                )
            } else {
                ScrollView(.horizontal, showsIndicators: false) {
                    LazyHStack(alignment: .top, spacing: Metrics.space12) {
                        ForEach(entries) { entry in
                            NavigationLink(value: entry) {
                                CoverCard(entry: entry)
                                    .frame(width: Metrics.coverWidth)
                            }
                            .buttonStyle(.plain)
                        }
                    }
                }
            }
        }
    }

    private func recentLogsSection(_ logs: [RecentLog]) -> some View {
        VStack(alignment: .leading, spacing: Metrics.space12) {
            SectionHeader(title: "Recent log entries")
            if logs.isEmpty {
                EmptyState(message: "No log entries yet.")
            } else {
                GroupedCard {
                    VStack(spacing: 0) {
                        ForEach(logs) { recent in
                            NavigationLink(value: recent.entry) {
                                RecentLogRow(recent: recent)
                            }
                            .buttonStyle(.plain)
                            if recent.id != logs.last?.id {
                                Divider()
                                    .padding(.leading, Metrics.space16)
                            }
                        }
                    }
                }
            }
        }
    }
}

private struct RecentLogRow: View {
    let recent: RecentLog

    var body: some View {
        VStack(alignment: .leading, spacing: Metrics.space4) {
            HStack(alignment: .firstTextBaseline, spacing: Metrics.space8) {
                Text(recent.entry.item.title)
                    .font(TypeRamp.headline)
                    .foregroundStyle(Palette.label)
                    .lineLimit(2)
                Spacer(minLength: 0)
                if let overallStars = recent.log.overallStars {
                    Text("★ \(LogEntry.starsText(forStars: overallStars))")
                        .font(TypeRamp.footnote)
                        .foregroundStyle(Palette.secondaryLabel)
                }
                Image(systemName: "chevron.right")
                    .font(TypeRamp.footnote.weight(.semibold))
                    .foregroundStyle(Palette.secondaryLabel)
            }
            Text(meta)
                .font(TypeRamp.footnote)
                .foregroundStyle(Palette.secondaryLabel)
            if let preview = recent.log.reviewPreview {
                Text(preview)
                    .font(TypeRamp.subheadline)
                    .foregroundStyle(Palette.secondaryLabel)
                    .lineLimit(2)
            }
        }
        .padding(Metrics.space16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .contentShape(Rectangle())
        .accessibilityElement(children: .combine)
    }

    private var meta: String {
        let type = recent.entry.item.type.singularTitle
        if let finished = recent.log.finishedOn {
            return "\(type) · finished \(finished.displayValue)"
        }
        return type
    }
}
