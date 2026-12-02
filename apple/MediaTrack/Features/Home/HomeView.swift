import SwiftUI

struct HomeView: View {
    let api: APIClient

    @Environment(AppModel.self) private var app
    @State private var model = HomeModel()
    @State private var progressPosition: LibraryEntry.ID?

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 0) {
                homeSections
            }
        }
        #if os(macOS)
            .ignoresSafeArea(edges: [])
        #else
            .ignoresSafeArea(edges: model.hero == nil ? [] : .top)
        #endif
        .background(Palette.groupedBackground)
        #if os(macOS)
            .navigationTitle("Home")
        #else
            .navigationTitle(model.hero == nil ? "Home" : "")
        #endif
        .heroToolbarBackground(hidden: model.hero != nil)
        .refreshable {
            await model.load(api: api)
        }
        .task {
            await model.load(api: api)
        }
        #if os(iOS)
            .toolbar {
                ToolbarItem(placement: .primaryAction) {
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
        #endif
    }

    private var homeSections: some View {
        VStack(alignment: .leading, spacing: 0) {
            #if os(iOS)
                if let hero = model.hero {
                    HeroSection(entry: hero)
                }
            #endif

            VStack(alignment: .leading, spacing: Metrics.space24) {
                if let errorMessage = model.errorMessage {
                    ErrorBanner(message: errorMessage)
                }

                if let home = model.home {
                    #if os(macOS)
                        macInProgressSection(home.inProgress)
                    #else
                        if model.hero == nil {
                            inProgressSection(home.inProgress)
                        } else if !model.otherInProgress.isEmpty {
                            inProgressSection(model.otherInProgress)
                        }
                    #endif
                    recentLogsSection(home.recentLogs)
                } else if model.isLoading {
                    ProgressView()
                        .frame(maxWidth: .infinity)
                        .padding(.top, Metrics.space32)
                }

                #if os(iOS)
                    TmdbAttribution()
                        .padding(.top, Metrics.space8)
                #endif
            }
            .padding(.horizontal, Metrics.screenMargin)
            .padding(.vertical, Metrics.space16)
        }
    }

    #if os(macOS)
        private func progress(for entry: LibraryEntry) -> EpisodeProgress? {
            model.home?.progress(for: entry)
        }

        private func macInProgressSection(_ entries: [LibraryEntry]) -> some View {
            VStack(alignment: .leading, spacing: Metrics.space12) {
                HStack {
                    SectionHeader(title: "In progress")
                    Spacer(minLength: 0)
                    if entries.count > 1 {
                        progressNavigation(entries)
                    }
                }
                if entries.isEmpty {
                    EmptyState(
                        message:
                            "Nothing in progress. Set an item's status to In progress to see it here."
                    )
                } else {
                    ScrollView(.horizontal, showsIndicators: false) {
                        LazyHStack(spacing: Metrics.space12) {
                            ForEach(entries) { entry in
                                NavigationLink(value: entry) {
                                    ProgressCard(entry: entry, progress: progress(for: entry))
                                        .frame(width: Metrics.progressCardWidth)
                                }
                                .buttonStyle(.plain)
                            }
                        }
                        .scrollTargetLayout()
                    }
                    .scrollPosition(id: $progressPosition, anchor: .leading)
                }
            }
        }

        private func progressNavigation(_ entries: [LibraryEntry]) -> some View {
            let index = entries.firstIndex { $0.id == progressPosition } ?? 0
            return HStack(spacing: 0) {
                Button {
                    stepProgress(by: -1, in: entries)
                } label: {
                    Image(systemName: "chevron.left")
                        .frame(width: 40, height: 30)
                        .contentShape(Rectangle())
                }
                .disabled(index == 0)
                .accessibilityLabel("Previous in progress item")
                Divider()
                    .frame(height: 18)
                Button {
                    stepProgress(by: 1, in: entries)
                } label: {
                    Image(systemName: "chevron.right")
                        .frame(width: 40, height: 30)
                        .contentShape(Rectangle())
                }
                .disabled(index == entries.count - 1)
                .accessibilityLabel("Next in progress item")
            }
            .font(.body.weight(.semibold))
            .foregroundStyle(Palette.label)
            .buttonStyle(.plain)
            .modifier(GlassCapsuleStyle())
        }

        private func stepProgress(by offset: Int, in entries: [LibraryEntry]) {
            let current = entries.firstIndex { $0.id == progressPosition } ?? 0
            let target = min(max(current + offset, 0), entries.count - 1)
            withAnimation {
                progressPosition = entries[target].id
            }
        }
    #endif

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
            SectionHeader(title: "Recently logged")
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
        HStack(alignment: .top, spacing: Metrics.space12) {
            CoverImage(url: recent.entry.item.coverUrl)
                .frame(width: 34)
            details
        }
        .padding(Metrics.space16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .contentShape(Rectangle())
        .accessibilityElement(children: .combine)
    }

    private var details: some View {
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
    }

    private var meta: String {
        let type = recent.entry.item.type.singularTitle
        if let finished = recent.log.finishedOn {
            return "\(type) · finished \(finished.displayValue)"
        }
        return type
    }
}

#if os(iOS)
    private struct HeroSection: View {
        let entry: LibraryEntry

        var body: some View {
            VStack(alignment: .leading, spacing: Metrics.space8) {
                HeroBackdrop(url: entry.item.coverUrl)
                VStack(alignment: .leading, spacing: 6) {
                    Text(entry.item.type.heroEyebrow).eyebrow()
                    Text(entry.item.title)
                        .font(TypeRamp.largeTitle)
                        .foregroundStyle(Palette.label)
                        .lineLimit(3)
                    Text(meta)
                        .font(TypeRamp.footnote)
                        .foregroundStyle(Palette.secondaryLabel)
                    NavigationLink(value: entry) {
                        Text("Open")
                            .font(TypeRamp.headline)
                            .foregroundStyle(Palette.onAccent)
                            .padding(.horizontal, Metrics.space20)
                            .frame(minHeight: Metrics.minHitTarget)
                            .background(Palette.accent, in: Capsule())
                    }
                    .buttonStyle(.plain)
                    .padding(.top, 6)
                    .accessibilityLabel("Open \(entry.item.title)")
                }
                .padding(.horizontal, Metrics.screenMargin)
            }
        }

        private var meta: String {
            [entry.item.year.map(String.init), entry.status.label]
                .compactMap { $0 }
                .joined(separator: " · ")
        }
    }
#endif

#if os(macOS)
    private struct GlassCapsuleStyle: ViewModifier {
        func body(content: Content) -> some View {
            if #available(macOS 26, *) {
                content.glassEffect(.regular, in: .capsule)
            } else {
                content.background(.regularMaterial, in: Capsule())
            }
        }
    }
#endif
