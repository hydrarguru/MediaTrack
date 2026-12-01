# TODO

## Roadmap

1. Check the Cinema design on devices: safe areas under the pill and hero, light status bar icons over heroes, sheet tops under the status bar, swipe-to-delete direction, VoiceOver and TalkBack passes

## Later

- Wide TMDB backdrops for heroes
- Next-episode action on the Home hero
- Cinema look in the SwiftUI app (Part B of docs/superpowers/plans/2026-12-01-cinema-design-system.md, after feat/native-ios-scaffold merges)
- Native SwiftUI iOS app (follows docs/superpowers/specs/2026-12-01-ios-design-system-design.md)
- Web client (revisit Avalonia Browser accessibility vs. a separate web client)
- Follow the system text size (iOS Dynamic Type)
- Respect the OS reduced-motion setting once the app has transitions
- Swipe actions on log rows that reveal Edit and Delete (today a left swipe asks to delete)

- Show TV progress (next episode, x of y watched) on library cards

- Stats page
- Tags and custom lists
- Import from other sites (Letterboxd, Goodreads CSV)
- Type-specific fields (game platform and hours, book format and page progress, where a movie was watched)
- Secure persistent token storage on clients
- Multiple users
- Offline support and sync
- Apply migrations outside app startup when running more than one API instance
- Host the API on Fly.io: `fly.toml` (single machine, health check on `/health`), managed Postgres or Neon, catalog keys via `fly secrets`, HTTPS URL for release mobile builds
