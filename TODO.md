# TODO

## Roadmap

1. Check the iOS-style design on devices: iOS safe areas under the tab bar, swipe-to-delete direction, VoiceOver and TalkBack passes

## Later

- Native SwiftUI iOS app: finish log editing, episode tracking, iPad sidebar and reselect-tab-to-root (scaffold in `ios/`, see docs/ios.md)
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
