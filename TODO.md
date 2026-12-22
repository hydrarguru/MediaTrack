# TODO

## Roadmap

1. Check the Cinema design on devices: safe areas under the pill and hero, light status bar icons over heroes, sheet tops under the status bar, swipe-to-delete direction, VoiceOver and TalkBack passes
2. Check the macOS window against the Avalonia wide-window shell: sidebar selection, item detail scrolling under the hero cover, keyboard-only navigation

## Later

- Log out on narrow windows: below the 700 breakpoint the sidebar (and so the status and Log out button) is hidden
- Log out automatically when the API returns 401 instead of showing an error on the page
- Server-side token revocation if the API adds a logout or revoke endpoint for bearer tokens
- Wide TMDB backdrops for heroes
- Next-episode action on the Home hero
- Native SwiftUI iOS app: finish log editing, episode tracking, iPad sidebar and reselect-tab-to-root (scaffold in `apple/`, see docs/apple.md)
- Native SwiftUI macOS app: app icon, further menu-bar commands and keyboard shortcuts, a settings window for the API address, sandbox entitlements, and a test target (scaffold in `apple/MediaTrackMac`)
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
- Host the API on Fly.io: `fly.toml` (single machine, health check on `/health`), the Supabase database from `docs/supabase.md`, catalog keys via `fly secrets`, HTTPS URL for release mobile builds
