import Foundation
import SwiftUI

struct LibraryView: View {
    let api: APIClient
    @Binding var type: MediaType

    @State private var model = LibraryModel()
    @State private var statusFilter: LibraryStatus?
    @State private var sort: LibrarySort = .recentlyUpdated

    private var columns: [GridItem] {
        [
            GridItem(
                .adaptive(minimum: Metrics.gridMinimumWidth),
                spacing: Metrics.space12
            )
        ]
    }

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: Metrics.space16) {
                #if os(iOS)
                    Picker("Media type", selection: $type) {
                        ForEach(MediaType.allCases) { mediaType in
                            Text(mediaType.pluralTitle).tag(mediaType)
                        }
                    }
                    .pickerStyle(.segmented)
                #endif

                HStack(spacing: Metrics.space12) {
                    statusMenu
                    sortMenu
                    Spacer(minLength: 0)
                }

                if let errorMessage = model.errorMessage {
                    ErrorBanner(message: errorMessage)
                }

                if model.isLoading && model.entries.isEmpty {
                    ProgressView()
                        .frame(maxWidth: .infinity)
                        .padding(.top, Metrics.space32)
                } else if visibleEntries.isEmpty {
                    EmptyState(message: "No items to show.")
                } else {
                    LazyVGrid(columns: columns, alignment: .leading, spacing: Metrics.space16) {
                        ForEach(visibleEntries) { entry in
                            NavigationLink(value: entry) {
                                CoverCard(entry: entry)
                            }
                            .buttonStyle(.plain)
                        }
                    }
                }
            }
            .padding(.horizontal, Metrics.screenMargin)
            .padding(.vertical, Metrics.space16)
        }
        .background(Palette.groupedBackground)
        .navigationTitle(type.pluralTitle)
        .task(id: type) {
            await model.load(api: api, type: type)
        }
        .refreshable {
            await model.load(api: api, type: type)
        }
    }

    private var visibleEntries: [LibraryEntry] {
        let filtered =
            statusFilter.map { status in
                model.entries.filter { $0.status == status }
            } ?? model.entries

        switch sort {
        case .recentlyUpdated:
            return filtered.sorted { $0.updatedAt > $1.updatedAt }
        case .title:
            return filtered.sorted {
                $0.item.title.localizedStandardCompare($1.item.title) == .orderedAscending
            }
        }
    }

    private var statusMenu: some View {
        Menu {
            Picker("Status", selection: $statusFilter) {
                Text("All").tag(Optional<LibraryStatus>.none)
                ForEach(LibraryStatus.allCases) { status in
                    Text(status.label).tag(Optional(status))
                }
            }
        } label: {
            Label(
                statusFilter?.label ?? "All statuses",
                systemImage: "line.3.horizontal.decrease.circle"
            )
            .font(TypeRamp.subheadline)
            .frame(minHeight: Metrics.minHitTarget)
            .contentShape(Rectangle())
        }
    }

    private var sortMenu: some View {
        Menu {
            Picker("Sort", selection: $sort) {
                ForEach(LibrarySort.allCases) { option in
                    Text(option.label).tag(option)
                }
            }
        } label: {
            Label(sort.label, systemImage: "arrow.up.arrow.down")
                .font(TypeRamp.subheadline)
                .frame(minHeight: Metrics.minHitTarget)
                .contentShape(Rectangle())
        }
    }
}
