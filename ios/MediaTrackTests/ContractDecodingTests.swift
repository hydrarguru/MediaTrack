import Foundation
import Testing

@testable import MediaTrack

struct ContractDecodingTests {
    @Test
    func decodesHomePayloadFromTheApi() throws {
        let json = """
            {
              "inProgress": [
                {
                  "id": "0192D5A0-0000-7000-8000-000000000001",
                  "item": {
                    "source": "Tmdb",
                    "externalId": "238",
                    "type": "Movie",
                    "title": "The Godfather",
                    "year": 1972,
                    "coverUrl": "https://image.tmdb.org/t/p/w500/3bhkrj58Vtu7enYsRolD1fZdja1.jpg",
                    "overview": "The aging patriarch of an organized crime dynasty.",
                    "creator": null
                  },
                  "status": "InProgress",
                  "updatedAt": "2026-11-30T10:37:53.1234567+00:00"
                }
              ],
              "recentLogs": [
                {
                  "entry": {
                    "id": "0192D5A0-0000-7000-8000-000000000001",
                    "item": {
                      "source": "Tmdb",
                      "externalId": "238",
                      "type": "Movie",
                      "title": "The Godfather",
                      "year": 1972,
                      "coverUrl": null,
                      "overview": null,
                      "creator": null
                    },
                    "status": "InProgress",
                    "updatedAt": "2026-11-30T10:37:53+00:00"
                  },
                  "log": {
                    "id": "0192D5A0-0000-7000-8000-000000000002",
                    "libraryEntryId": "0192D5A0-0000-7000-8000-000000000001",
                    "startedOn": "2026-11-01",
                    "finishedOn": null,
                    "scores": { "story": 7, "acting": 8 },
                    "overallStars": 3.8,
                    "review": "A review",
                    "containsSpoilers": false,
                    "updatedAt": "2026-11-30T10:37:53+00:00"
                  }
                }
              ]
            }
            """

        let home = try JSONDecoder.mediaTrack().decode(HomeResponse.self, from: Data(json.utf8))

        #expect(home.inProgress.count == 1)
        #expect(home.inProgress.first?.status == .inProgress)
        #expect(home.recentLogs.first?.log.startedOn == LocalDate(iso: "2026-11-01"))
        #expect(home.recentLogs.first?.log.scores["story"] == 7)
        #expect(home.recentLogs.first?.log.overallStars == 3.8)
    }

    @Test
    func decodesCatalogItemsWithUnknownFieldsIgnored() throws {
        let json = """
            [
              {
                "source": "GoogleBooks",
                "externalId": "abc123",
                "type": "Book",
                "title": "A Book",
                "year": 2024,
                "coverUrl": null,
                "overview": null,
                "creator": "An Author",
                "unknownField": true
              }
            ]
            """

        let items = try JSONDecoder.mediaTrack().decode([CatalogItem].self, from: Data(json.utf8))

        #expect(items.first?.id == "GoogleBooks:abc123")
        #expect(items.first?.byline == "by An Author")
    }

    @Test
    func decodesProblemDetailsErrors() throws {
        let json = """
            {
              "title": "One or more validation errors occurred.",
              "errors": { "query": ["Enter a search term."] }
            }
            """

        let problem = try JSONDecoder().decode(ProblemDetails.self, from: Data(json.utf8))

        #expect(problem.firstMessage == "Enter a search term.")
    }
}
