import Foundation
import Testing

@testable import MediaTrack

@MainActor
struct ViewModelTests {
    @Test
    func homeLoadsInProgressAndLogs() async {
        let entry = Fixtures.libraryEntry()
        let recent = RecentLog(entry: entry, log: Fixtures.log(entryID: entry.id))
        let stub = StubAPI(
            home: HomeResponse(inProgress: [entry], recentLogs: [recent])
        )
        let model = HomeModel()

        await model.load(api: stub)

        #expect(model.home?.inProgress == [entry])
        #expect(model.home?.recentLogs == [recent])
        #expect(model.errorMessage == nil)
    }

    @Test
    func heroIsFirstInProgress() async {
        let heat = Fixtures.libraryEntry(item: Fixtures.catalogItem(title: "Heat"))
        let alien = Fixtures.libraryEntry(
            item: Fixtures.catalogItem(title: "Alien", externalId: "348"))
        let model = HomeModel()

        await model.load(
            api: StubAPI(home: HomeResponse(inProgress: [heat, alien], recentLogs: [])))

        #expect(model.hero == heat)
        #expect(model.otherInProgress == [alien])
    }

    @Test
    func homeExposesAllInProgressForTheCardSection() async {
        let heat = Fixtures.libraryEntry(item: Fixtures.catalogItem(title: "Heat"))
        let alien = Fixtures.libraryEntry(
            item: Fixtures.catalogItem(title: "Alien", externalId: "348"))
        let model = HomeModel()

        await model.load(
            api: StubAPI(home: HomeResponse(inProgress: [heat, alien], recentLogs: [])))

        #expect(model.inProgress == [heat, alien])
        #expect(model.hero == heat)
        #expect(model.otherInProgress == [alien])
    }

    @Test
    func noHeroWhenNothingInProgress() async {
        let model = HomeModel()

        await model.load(api: StubAPI(home: HomeResponse(inProgress: [], recentLogs: [])))

        #expect(model.hero == nil)
        #expect(model.otherInProgress.isEmpty)
    }

    @Test(arguments: [
        (MediaType.movie, "CONTINUE WATCHING"),
        (MediaType.tvShow, "CONTINUE WATCHING"),
        (MediaType.book, "CONTINUE READING"),
        (MediaType.game, "CONTINUE PLAYING"),
    ])
    func heroEyebrowPerType(type: MediaType, expected: String) {
        #expect(type.heroEyebrow == expected)
    }

    @Test
    func detailEyebrowShowsTypeAndYear() {
        #expect(Fixtures.catalogItem(year: 1995).eyebrow == "MOVIE · 1995")
        #expect(Fixtures.catalogItem(type: .book, year: nil).eyebrow == "BOOK")
    }

    @Test
    func homeShowsTheApiError() async {
        let stub = StubAPI(homeError: .unauthorized)
        let model = HomeModel()

        await model.load(api: stub)

        #expect(model.home == nil)
        #expect(model.errorMessage == APIError.unauthorized.localizedDescription)
    }

    @Test
    func libraryLoadsEntriesForAType() async {
        let entry = Fixtures.libraryEntry()
        let stub = StubAPI(library: [entry])
        let model = LibraryModel()

        await model.load(api: stub, type: .movie)

        #expect(model.entries == [entry])
        #expect(model.errorMessage == nil)
    }

    @Test
    func searchStoresResultsAndClearsThem() async {
        let item = Fixtures.catalogItem()
        let stub = StubAPI(search: [item])
        let model = SearchModel()

        await model.search(api: stub, type: .movie, query: "Heat")
        #expect(model.results == [item])

        model.clear()
        #expect(model.results.isEmpty)
    }

    @Test
    func searchMarksAnItemAddedOnlyAfterTheApiAcceptsIt() async {
        let item = Fixtures.catalogItem()
        let stub = StubAPI(addResponse: Fixtures.libraryEntry(item: item))
        let model = SearchModel()

        await model.add(api: stub, item: item, status: .planned)

        #expect(model.addedIDs.contains(item.id))
        #expect(model.errorMessage == nil)
        let requests = await stub.addRequests
        #expect(requests.first?.externalId == item.externalId)
    }

    @Test
    func searchDoesNotMarkAnItemAddedWhenTheAddFails() async {
        let item = Fixtures.catalogItem()
        let stub = StubAPI(addError: .server(status: 500, message: "Catalog is down."))
        let model = SearchModel()

        await model.add(api: stub, item: item, status: .planned)

        #expect(!model.addedIDs.contains(item.id))
        #expect(model.errorMessage == "Catalog is down.")
    }

    @Test
    func detailLoadsLogs() async {
        let entry = Fixtures.libraryEntry()
        let log = Fixtures.log(entryID: entry.id)
        let stub = StubAPI(logs: [log])
        let model = ItemDetailModel(status: entry.status)

        await model.load(api: stub, entry: entry)

        #expect(model.logs == [log])
    }

    @Test
    func detailSavesAStatusChange() async {
        let entry = Fixtures.libraryEntry(status: .inProgress)
        let stub = StubAPI(addResponse: entry)
        let model = ItemDetailModel(status: entry.status)

        await model.setStatus(.completed, api: stub, entry: entry)

        #expect(model.status == .completed)
        #expect(model.errorMessage == nil)
        let requests = await stub.addRequests
        #expect(requests.first?.status == .completed)
    }

    @Test
    func detailRollsBackAStatusChangeThatFails() async {
        let entry = Fixtures.libraryEntry(status: .inProgress)
        let stub = StubAPI(addError: .server(status: 500, message: "Try again."))
        let model = ItemDetailModel(status: entry.status)

        await model.setStatus(.completed, api: stub, entry: entry)

        #expect(model.status == .inProgress)
        #expect(model.errorMessage == "Try again.")
    }
}

@MainActor
struct ConnectionModelTests {
    @Test
    func startsChecking() {
        let model = ConnectionModel()

        #expect(model.state == .checking)
        #expect(model.label == "Checking…")
    }

    @Test
    func detailsListServerStatusAndLastCheck() async {
        let model = ConnectionModel()
        let server = URL(string: "http://localhost:5180/")!

        #expect(!model.details(server: server).contains("Last checked"))

        await model.refresh(api: StubAPI(health: [.success(true)]))
        let details = model.details(server: server)

        #expect(details.contains("Server: http://localhost:5180/"))
        #expect(details.contains("Status: Connected"))
        #expect(details.contains("Last checked: "))
    }

    @Test
    func healthyApiConnects() async {
        let model = ConnectionModel()

        await model.refresh(api: StubAPI(health: [.success(true)]))

        #expect(model.state == .connected)
        #expect(model.label == "Connected")
    }

    @Test
    func unhealthyApiIsUnreachable() async {
        let model = ConnectionModel()

        await model.refresh(api: StubAPI(health: [.success(false)]))

        #expect(model.state == .unreachable)
        #expect(model.label == "API unavailable")
    }

    @Test
    func threwErrorIsUnreachable() async {
        let model = ConnectionModel()

        await model.refresh(api: StubAPI(health: [.failure(.unauthorized)]))

        #expect(model.state == .unreachable)
        #expect(model.label == "API unavailable")
    }

    @Test
    func recoversOnTheNextRefresh() async {
        let model = ConnectionModel()
        let stub = StubAPI(health: [.success(false), .success(true)])

        await model.refresh(api: stub)
        #expect(model.state == .unreachable)

        await model.refresh(api: stub)
        #expect(model.state == .connected)
    }
}

@MainActor
struct ProgressCardTests {
    @Test
    func tvCardShowsWatchedEpisodesAndTheLastOne() {
        let show = Fixtures.libraryEntry(item: Fixtures.catalogItem(type: .tvShow))
        let card = ProgressCard(
            entry: show,
            progress: EpisodeProgress(entryId: show.id, watchedCount: 7, lastSeason: 2, lastEpisode: 5)
        )

        #expect(card.progressText == "7 episodes watched · last S2E5")
    }

    @Test
    func tvCardWithoutWatchesSaysSo() {
        let card = ProgressCard(entry: Fixtures.libraryEntry(item: Fixtures.catalogItem(type: .tvShow)))

        #expect(card.progressText == "No episodes watched yet")
    }

    @Test
    func otherTypesShowTheLastUpdate() {
        let card = ProgressCard(entry: Fixtures.libraryEntry(item: Fixtures.catalogItem(type: .movie)))

        #expect(card.progressText.hasPrefix("Updated "))
    }
}
