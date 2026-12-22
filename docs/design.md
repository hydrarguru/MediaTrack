# MediaTrack design

MediaTrack tracks and reviews movies, TV, books and games in one cross-platform app, replacing separate tracking sites. It is also a project for practicing C# with Avalonia.

## Product

**Scope v1**: one user, online-only, runs locally. Media types: Movies, TV (per-episode), Books, Games.

**Adding items**: search online catalogs; API proxies all catalog calls so keys never ship in clients.
- Movies + TV: TMDB
- Games: IGDB (Twitch developer app)
- Books: Google Books
- Catalog terms (keys, rate limits, attribution) are unverified from memory: verify each before building its slice.
- Catalog metadata (title, year, cover URL, source + external ID) is copied into our DB on add.

**Library**
- Status lifecycle: Planned → In progress → Completed, plus On hold, Dropped.
- Repeat consumption = separate dated log entries under one library item, each with its own scores and review.
- Rating: 5-point scale, half steps, all optional. Stored as int 1–10 (half-steps) so scale can change later.
- Preset criteria per media type (e.g. Movie: story, acting, rewatchability; Game: gameplay, story, replayability). Exact presets: builder's call, defined in code.
- Overall score = average of filled criteria, computed on read (not stored), shown with one decimal.
- Reviews: Markdown + spoiler flag.
- TV: per-episode watched mark with date + optional short note. Show-level log entries carry scores/reviews.

**UI**: one Cinema look on every platform, defined in [the Cinema design spec](superpowers/specs/2026-12-01-cinema-design-system-design.md): dark-first with a light mode, a cover-led hero on Item detail and the iOS Home, and a floating pill tab bar on phones. Layout and navigation rules come from [the iOS design system spec](superpowers/specs/2026-12-01-ios-design-system-design.md), built as a MediaTrack theme (`Themes/Tokens.axaml`, `Themes/Controls.axaml`) on top of FluentTheme. Wide windows get a sidebar (Home, Search, a separator, then Movies, TV, Books, Games); below 700pt it becomes the pill tab bar (Home, Library with a media-type segmented control, Search). Each tab keeps its own navigation stack. Phones draw edge to edge. Home = "in progress" across types + recent log entries. Item detail edits logs and episode notes in sheets. Native SwiftUI iOS and macOS clients in `apple/` follow the same tokens with Apple's controls; they are scaffolded and documented in [apple.md](apple.md).

**Future-proofing built in now** (cheap now, expensive later):
- Every user-owned row has `UserId`; real login via ASP.NET Core Identity.
- IDs are `Guid` v7, client-generatable; every row has `UpdatedAt`; soft delete via `DeletedAt` + EF global query filter (enables later offline sync).
- Containerized deployment from the start.

**Non-goals v1 (go to TODO.md)**: stats page, tags/custom lists, import from other sites, type-specific fields (platform, hours, page progress), offline/sync, multiple users, Browser/WASM target, secure persistent token storage.

**TMDB terms** ([terms of use](https://www.themoviedb.org/api-terms-of-use)): the app shows the TMDB logo and the notice "This application uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB." It sits in the About window on desktop and under Home on iOS. Cached TMDB metadata must be refreshed within 6 months. Commercial use needs a separate agreement.

## Architecture

- **Structure**: shared contracts.
  - `src/MediaTrack.Api`: ASP.NET Core Minimal APIs, features by folder (`Auth/`, `Catalog/`, `Library/`), EF Core + Npgsql.
  - `src/MediaTrack.Contracts`: request/response records shared by API and client.
  - `src/MediaTrack.Client` (shared Avalonia UI, CommunityToolkit.Mvvm) + `.Desktop` head (mobile is the native SwiftUI app) from `avalonia.xplat`; Browser head removed.
  - `apple/`: native SwiftUI apps (one Xcode 16 project, Swift 6, iOS 17 and macOS 15 targets) with tokens and contracts mirrored from the Avalonia client, plus their own API client; see [apple.md](apple.md).
  - `tests/MediaTrack.Api.Tests`, `tests/MediaTrack.Client.Tests` (xUnit).
- **Auth**: Identity + `MapIdentityApi` bearer tokens under `/api/auth`. Registration is rejected once any user exists (you create the one account; strangers on the LAN or a future host can't sign up). v1 client keeps tokens in memory (log in per launch); secure storage is a TODO.
- **IDs from clients**: create requests carry a client-generated `Guid` v7; repeating a request with the same ID returns the existing record (idempotent), so the contracts are sync-ready now.
- **Re-adding a removed item** restores the soft-deleted `LibraryEntry` with its history (one entry per user + item, ever). `POST` for an item already active in the library updates its status.
- **Phones on Wi-Fi in v1**: in Development the API listens on all interfaces (plain HTTP); the client's API base URL is editable on the login screen and remembered; iOS gets a local-networking ATS exception for debug builds. Exact platform settings: verify against current Apple docs when building.
- **DB**: Postgres in OrbStack via `compose.yaml`. EF Core migrations; applied at API startup (single instance only; noted as a shortcut). Supabase can host the database instead, through the connection string alone; see [supabase.md](supabase.md).
- **Container**: API image from a `Dockerfile`, so `docker compose up` builds and runs the API next to Postgres.
- **Secrets**: `dotnet user-secrets` locally (`Tmdb:ApiKey`), env vars (`Tmdb__ApiKey`) in compose/CI. Repo is public, so no keys in git.
- **Testing**: xUnit; API integration tests via `WebApplicationFactory` + Testcontainers Postgres; catalog HTTP faked with a stub handler; ViewModel unit tests; Avalonia.Headless smoke test. TDD per the user's global rules. The native iOS client has Swift Testing unit tests, run from Xcode; they are not in CI.
- **Style**: CSharpier (local dotnet tool), `.editorconfig`, `Nullable` on, `TreatWarningsAsErrors`, `AnalysisLevel` latest-recommended via `Directory.Build.props`; CPM via `Directory.Packages.props`; `global.json` pins SDK 10.0.403 (`rollForward: latestFeature`).
- **Repo**: public GitHub, MIT. `main` is protected: both CI jobs must pass, auto-merge is on. GitHub Actions on PR/push: CSharpier check, build, test (ubuntu, Docker available).
- **Local mobile tooling deferred**: a desktop-only solution filter (`MediaTrack.Desktop.slnf`) for daily work; the native apps build with Xcode (see `docs/setup.md`).
- **Versioning**: SemVer, start `0.1.0` in `Directory.Build.props`, `CHANGELOG.md`. Branches `<type>/<kebab>`.

## Approaches considered

- **Shared contracts (chosen)**: Api + Contracts + Client with platform heads. Fewest projects that still split client and server; shared request/response types keep both sides in sync.
- **Clean Architecture**: Domain/Application/Infrastructure/Api. Rejected: too many layers for a mostly CRUD app.
- **Shared contracts + .NET Aspire**: rejected for now; can be added later without restructuring.

## Smaller decisions

- Registration closes after the first account exists; no registry push in CI until there's a host.
- Overall score skips empty criteria and is computed on read; shown with one decimal.
- Single `TmdbClient` typed `HttpClient`, no catalog abstraction until a second source exists.
- v1 tokens in memory only; migrations applied at API startup.
- Desktop-only `.slnf` for daily builds.
- Client services are composed by hand in `App` instead of a DI container; add one when the object graph grows.
- Adding an item sends only its catalog source and id; the API fetches the details from TMDB itself, so clients can't plant wrong metadata in the shared catalog cache.
- Cover images load straight from TMDB's image CDN (`w500` size).
- Criteria presets (five per type) live in `MediaTrack.Contracts/Criteria.cs` so the API validates and the client renders the same list.
- Log entries are saved with `PUT /api/library/{entryId}/logs/{logId}` (client-generated id, create or update); scores are stored in their own `LogScores` table.
- Reviews render with Markdown.Avalonia.Tight (MIT).
- TV seasons and episodes come live from TMDB through the API; only watch marks are stored (`EpisodeWatches`: entry, season, episode, date, note). Specials (season 0) are listed last.
- Google Books needs an API key (`GoogleBooks:ApiKey`). Search asks for `printType=books`, 20 results. Titles include the subtitle, the year comes from the first four digits of `publishedDate`, cover thumbnails are switched to https, and HTML is stripped from descriptions.
- Catalog items carry an optional `Creator` (book authors; game developers later).
- Login text fields use the `TextBox.field` style (fill background, 1 px `FieldBorderColor` border, `RadiusCell`, 14/10 padding, accent border at 2 px on focus) with a `caption` label above each box. The style is scoped to `field` so the search box keeps its Fluent look; `FieldBorderColor` meets 3:1 against `GroupedBackgroundColor` in both themes.
- The wide-window sidebar footer shows API connectivity: an 8 px dot (`StatusOnlineColor`, `DestructiveColor`, or `SecondaryLabelBrush` while checking) plus a `caption` label reading "Checking…", "Connected", or "API unavailable". `ConnectionStatusViewModel` polls `GET /health` every 30 s while the shell is attached; a 503 counts as unavailable. Status never relies on colour alone, and the label is an ARIA live region.
- Log out in the current apps is client-side: it clears the access token in `ApiClient` and returns to the login screen. Cookie logins end through `POST /api/auth/logout`. That clears the browser's cookie, but neither a copied cookie nor a bearer token can be revoked on the server (`TODO.md`).
- Google Books branding: on iOS the "Powered by Google" notice sits next to book results; on desktop it moved into the About window (the user accepted the deviation from Google's next-to-results guidance). Each result still links to its Google Books page. The official logo is a TODO.

## Archive

Android decisions from before the Avalonia Android head was removed (no Android release is planned). Kept for reference only; none of this applies to the current code.

- **Structure**: the shared Avalonia client had `.Android` and `.iOS` heads alongside `.Desktop`.
- **Phones on Wi-Fi**: Android allowed cleartext traffic for debug builds only.
- **CI**: a separate Android build job ran next to `build-test`; both had to pass for `main`.
- **Tooling**: the Android head built once the tooling from `docs/setup.md` was installed.
