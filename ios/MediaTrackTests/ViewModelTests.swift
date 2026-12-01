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
