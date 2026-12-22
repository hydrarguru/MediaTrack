# Changelog

All notable changes to this project are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- The API can use a hosted Supabase database: set `MEDIATRACK_DB` for Docker or the `ConnectionStrings:Default` user secret for `dotnet run`. See `docs/supabase.md` for setup, copying a library and backups.
- `POST /api/auth/logout` ends a cookie login.
- Website (`web/`) with everything the desktop app does, built with Svelte.

### Security

- ASP.NET Core and EF Core packages updated to 10.0.16, which fixes [GHSA-47j5-f64q-w7xc](https://github.com/advisories/GHSA-47j5-f64q-w7xc) and unblocks builds.

## [0.5.1] - 2026-12-03

### Fixed

- Desktop sessions refresh their token and retry once after a 401 instead of failing after an hour.
- Timeouts and malformed API replies show an error instead of crashing the desktop app.
- Covers are cached, decoded at a smaller size, limited to six downloads at once, and a failed cover no longer crashes the app.
- The dev Postgres port is bound to localhost only.
- Home and library order follow the latest episode mark or log save.
- Repeated or racing add, log save and episode mark requests no longer return 500; reusing a removed entry's id for another item returns 409.
- The TMDB refresh keeps successful refreshes when one item fails and moves failing items to the back of the queue.
- Episode marks reject negative seasons and a missing date; an unknown season returns 404.
- Two simultaneous first registrations can no longer create two accounts.

### Changed

- Desktop login and register refuse plain `http://` unless the host is loopback, `.local` or a private LAN address.
- The Google Books key is sent in the `X-Goog-Api-Key` header instead of the URL.
- One shared lookup and validation helper for library entries.

## [0.5.0] - 2026-12-02

### Changed

- Cinema design: cover-led Home and item detail heroes, dark and light palettes, floating pill tab bar, edge-to-edge on phones.
- Sidebar sections get a 4 px gap between buttons.
- Login text fields use a bordered `field` style with a visible label above each box and an accent border on focus; the error banner wraps long messages.
- Search is its own page again on every platform, directly under Home in the desktop sidebar, with a separator before the library sections.
- In-progress cards are narrower, drop the Open label, highlight on hover with a pointer cursor, and show watched episodes (TV) or the last update. `GET /api/home` gains `episodeProgress`.
- Hovering the connection status shows the server, status and last check time on both desktop apps.
- macOS: glass previous/next buttons for in-progress cards, a centered login page and an aligned sidebar footer.
- Attributions moved into the About window on desktop; iOS keeps its Home and Search notices.

### Removed

- Avalonia iOS head (`src/MediaTrack.Client.iOS`); iOS is the native SwiftUI app.
- Avalonia Android head (`src/MediaTrack.Client.Android`).
- Android build job from CI.
- The macOS sidebar toggle, the empty unified toolbar strip and the window toolbar on top-level pages.

### Added

- Sidebar footer shows the API connection status ("Checking…", "Connected", or "API unavailable") from `GET /health`, polled every 30 seconds, with a coloured dot and text.
- Log out button in the sidebar footer: clears the in-memory token, stops status polling, and returns to the login screen with the saved API address and blank credentials.
- Sidebar icons and an Account menu (About MediaTrack, Log out) in the Avalonia client.
- An About window on macOS and Avalonia with the app version, the TMDB and Google Books credits, the IGDB credit and the copyright line.
- API connection status in the macOS sidebar, polled from `GET /health` every 30 seconds.
- Home in-progress cover cards: blurred cover backdrop, sharp thumbnail, title, type/year/status and an Open affordance.
- Solution scaffold: API, contracts, Avalonia client (Desktop, Android, iOS), tests, CI.
- Owner account via ASP.NET Core Identity; registration closes after the first account.
- Movie search through TMDB, add to library with a status, and a Movies grid with status filter and sort.
- Removing and re-adding a movie restores its library entry.
- Log entries per library item: start and finish dates, preset criteria scores (0.5–5 stars), overall score as their average, Markdown reviews with a spoiler flag.
- Item detail page: change status, add, edit and delete log entries.
- TV: search TMDB shows, TV library page, seasons with watched progress, per-episode watched marks with an optional note, "mark season watched".
- Books: search Google Books, Books library page, authors shown on results and detail pages, link to each book's Google Books page.
- Games: search IGDB (main games, expansions, remakes, remasters and ports; no editions, bundles, mods or small DLC), Games library page, developers shown on results and detail pages.
- TMDB logo and notice plus the "powered by Google" image: in the About window on desktop, under Home and next to book results on iOS.
- Home page (the app's start page): in-progress items across all types and the 10 most recently saved log entries, with spoiler reviews hidden.
- Daily background refresh of TMDB metadata older than 150 days, to stay within TMDB's 6-month caching limit.
- iOS-style design system on every platform: color, type and spacing tokens (WCAG 2.2 AA contrast checked in tests), 44pt touch targets, visible focus ring, light and dark mode.
- Responsive shell: sidebar on wide windows, a bottom pill tab bar (Home, Library) on narrow windows, with a navigation stack per tab.
- Item detail: log editor and episode notes open in sheets, half-step star ratings, delete asks for confirmation (also from a left swipe), Escape closes sheets.
- Native SwiftUI iOS app scaffold in `apple/`: Xcode 16 project and shared scheme, design-system tokens, contract models, bearer-token API client, sign-in, Home, Library, Search and item detail. Swift Testing unit tests cover view-model flows, date and UUIDv7 handling, criteria presets and JSON decoding.
- Native SwiftUI macOS app scaffold in `apple/MediaTrackMac`: a second target in the same Xcode project, sharing the models, API client, design system and feature views with the iOS app, with a split-view sidebar shell, a transparent title bar that places the window controls on the app content, and light/dark tokens resolved through `NSColor`.
- The iOS app builds for iPhone and iPad only; on a Mac, the native macOS target replaces the Designed for iPad build.
