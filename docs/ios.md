# Native iOS app

A native SwiftUI client lives in `ios/`, alongside the cross-platform Avalonia client. It follows the [iOS design system spec](superpowers/specs/2026-12-01-ios-design-system-design.md) with Apple's own controls, so the two apps share the same tokens and interaction rules without sharing UI code.

This is a scaffold, not feature parity yet.

## What works

- Sign in against the existing API, with the API address remembered between launches and the bearer token kept in memory.
- Home: in-progress items and the ten most recent log entries.
- Library: Movies, TV, Books and Games, with a status filter and sorting.
- Search: TMDB, Google Books and IGDB results, with an "Add as" status.
- Item detail: cover, metadata, status changes, logs with scores and spoiler-hidden reviews.

## Not in the scaffold

- Log editor sheets and episode tracking.
- iPad sidebar and reselect-tab-to-pop.
- Keychain token storage and a refresh flow.
- Offline support; sign-out lives on Home only; lists refresh on pull instead of after every edit.
- Swift build and test jobs in CI.

## Requirements

- Xcode 16 or newer (the project uses file-system synchronized groups and Swift 6).
- iOS 17 or newer on the simulator or device.
- The API running locally; see [setup](setup.md).

## Run

1. Open `ios/MediaTrack.xcodeproj` in Xcode.
2. Pick the `MediaTrack` scheme and a simulator.
3. Run the app. On the login screen, `http://localhost:5180/` is the default API address.
4. For a device, use the Mac's address on the same Wi-Fi (`http://<mac-ip>:5180/`), choose a signing team for the target, and accept the local-network prompt.

## Tests

The test target uses Swift Testing.

```sh
xcodebuild test -project ios/MediaTrack.xcodeproj -scheme MediaTrack \
  -destination 'platform=iOS Simulator,name=iPhone 16'
```

Use a simulator that is installed on your machine. The tests cover request and error flows in the view models (with a stubbed API), contract decoding, LocalDate and UUIDv7 handling, and the criteria presets.

## Layout

- `ios/MediaTrack/App`: entry point, sign-in state, tab shell.
- `ios/MediaTrack/DesignSystem`: color, type and spacing tokens plus shared components.
- `ios/MediaTrack/Models`: Swift mirrors of `src/MediaTrack.Contracts`.
- `ios/MediaTrack/Networking`: bearer-token API client, errors and JSON decoding.
- `ios/MediaTrack/Features`: Login, Home, Library, Search and Item detail.
- `ios/MediaTrack/Resources/Assets.xcassets`: app icon, accent color and attribution images.
- `ios/MediaTrackTests`: unit tests.
- `ios/Config/Info.plist`: bundle metadata and the local-network exception.

## Decisions

- iOS 17 minimum, so the app can use Observation (`@Observable`) and `NavigationStack`.
- Swift 6 language mode and strict concurrency: `APIClient` is an actor implementing `MediaTrackAPI`, and view models are main-actor isolated. Tests swap in a stub actor.
- Semantic system fonts (SF Pro) and native text styles, so Dynamic Type works. The Avalonia client uses Inter because SF Pro is licensed for Apple platforms only.
- Color, spacing and radius tokens mirror `src/MediaTrack.Client/Themes/Tokens.axaml`. Changing a token means changing both clients.
- Native controls: grouped `Form` and `List`, segmented `Picker`, menus and one `NavigationStack` per tab.
- The bearer token is not persisted, matching the Avalonia v1 behavior.
- Client-generated IDs use UUIDv7, matching the shared contract convention.
- New Swift files added under `MediaTrack/` are picked up automatically by the synchronized folder groups.

## Bundle identifier

The native app uses `io.github.hydrarguru.mediatrack.ios`, distinct from the Avalonia iOS head's `io.github.hydrarguru.mediatrack`, so device installs do not collide. Both show the same display name. Change `PRODUCT_BUNDLE_IDENTIFIER` in the target's build settings (or Xcode's General tab); `ios/Config/Info.plist` reads it from the build setting.
