# Native Apple apps

Native SwiftUI clients for iOS and macOS live in `apple/`, alongside the cross-platform Avalonia client. They follow the [iOS design system spec](superpowers/specs/2026-12-01-ios-design-system-design.md) with Apple's own controls, so the apps share the same tokens and interaction rules without sharing UI code with Avalonia.

One Xcode project holds both apps. The `MediaTrack` target builds the iOS app, `MediaTrackMac` builds the macOS app, and both compile the same `MediaTrack/` sources; platform-only code sits behind `#if os(iOS)` or under `MediaTrackMac/`.

These are scaffolds, not feature parity yet.

## What works

- Sign in against the existing API, with the API address remembered between launches and the bearer token kept in memory.
- Home: in-progress items and the ten most recent log entries. On macOS the in-progress items are cover cards with watched-episode progress.
- Library: Movies, TV, Books and Games, with a status filter and sorting.
- Search: TMDB, Google Books and IGDB results, with an "Add as" status. iOS has a Search tab; macOS has a Search sidebar item.
- Item detail: cover, metadata, status changes, logs with scores and spoiler-hidden reviews.
- iOS: floating pill tab bar (Home, Library, Search), one navigation stack per tab, segmented media-type picker.
- macOS: `NavigationSplitView` sidebar (Home, Search, separator, Movies, TV, Books, Games), API connection status and an Account menu (About MediaTrack, Sign out) under the sidebar, an About window in the app menu, traffic lights integrated into a transparent title bar with no unified toolbar, window at 1100×760 by default (860×560 minimum).

## Not in the scaffold

- Log editor sheets and episode tracking.
- iPad sidebar and reselect-tab-to-pop.
- Keychain token storage and a refresh flow.
- Offline support; sign-out lives on Home (iOS) and in the sidebar (macOS); lists refresh on pull instead of after every edit.
- macOS: app icon, further menu-bar commands and keyboard shortcuts, a settings window for the API address, sandbox entitlements, and a test target.
- Swift build and test jobs in CI.

## Requirements

- Xcode 16 or newer (the project uses file-system synchronized groups and Swift 6).
- iOS 17 or newer on the simulator or device.
- macOS 15 or newer.
- The API running locally; see [setup](setup.md).

## Run

1. Open `apple/MediaTrack.xcodeproj` in Xcode.
2. Pick the `MediaTrack` scheme and a simulator, or the `MediaTrackMac` scheme and "My Mac".
3. Run the app. On the login screen, `http://localhost:5180/` is the default API address.
4. For an iOS device, use the Mac's address on the same Wi-Fi (`http://<mac-ip>:5180/`), choose a signing team for the target, and accept the local-network prompt.

The `MediaTrack` scheme builds for iOS only; the iOS app has no "My Mac (Designed for iPad)" destination. Both apps are called MediaTrack, so check the scheme name before running.

From the command line:

```sh
xcodebuild build -project apple/MediaTrack.xcodeproj -scheme MediaTrackMac -destination 'platform=macOS'
```

## Tests

The test target uses Swift Testing and runs against the iOS app.

```sh
xcodebuild test -project apple/MediaTrack.xcodeproj -scheme MediaTrack \
  -destination 'platform=iOS Simulator,name=iPhone 16'
```

Use a simulator that is installed on your machine. The tests cover request and error flows in the view models (with a stubbed API), contract decoding, LocalDate and UUIDv7 handling, and the criteria presets.

## Layout

- `apple/MediaTrack/App`: entry point, sign-in state, iOS tab shell.
- `apple/MediaTrack/DesignSystem`: color, type and spacing tokens, shared components, and the platform modifiers that keep one view source compiling on both platforms.
- `apple/MediaTrack/Models`: Swift mirrors of `src/MediaTrack.Contracts`.
- `apple/MediaTrack/Networking`: bearer-token API client, errors and JSON decoding.
- `apple/MediaTrack/Features`: Login, Home, Library, Search and Item detail, shared by both apps.
- `apple/MediaTrack/Resources/Assets.xcassets`: app icon, accent color and attribution images.
- `apple/MediaTrackMac`: the macOS sidebar shell, the transparent-title-bar window chrome and the About window.
- `apple/MediaTrackTests`: unit tests.
- `apple/Config/Info.plist`, `apple/Config/Info-macOS.plist`: per-platform bundle metadata and the local-network exception.

## Decisions

- iOS 17 minimum, so the app can use Observation (`@Observable`) and `NavigationStack`; macOS 15 minimum, comfortably above the macOS 14 that Observation needs.
- Swift 6 language mode and strict concurrency: `APIClient` is an actor implementing `MediaTrackAPI`, and view models are main-actor isolated. Tests swap in a stub actor.
- Semantic system fonts (SF Pro) and native text styles, so Dynamic Type works. The Avalonia client uses Inter because SF Pro is licensed for Apple platforms only.
- Color, spacing and radius tokens mirror `src/MediaTrack.Client/Themes/Tokens.axaml`. Changing a token means changing both clients.
- Native controls: grouped `Form` and `List`, segmented `Picker`, menus, one `NavigationStack` per iOS tab, a `NavigationSplitView` on macOS.
- The macOS window uses a transparent title bar with the title text and separator hidden, so the window controls sit on the app's content instead of a separate bar; the unified toolbar and the sidebar toggle are removed. The iOS target sets `SUPPORTS_MAC_DESIGNED_FOR_IPHONE_IPAD = NO`; the Mac gets the native target, not the iPad build.
- Adaptive colors resolve through `UIColor` on iOS and `NSColor` on macOS, so both apps get light and dark mode from one token set.
- The bearer token is not persisted, matching the Avalonia v1 behavior.
- Client-generated IDs use UUIDv7, matching the shared contract convention.
- New Swift files added under `MediaTrack/` or `MediaTrackMac/` are picked up automatically by the synchronized folder groups.
- The macOS app runs outside the App Sandbox for now; enabling it needs a network-client entitlement first.

## Bundle identifiers

The native apps use `io.github.hydrarguru.mediatrack.ios` and `io.github.hydrarguru.mediatrack.macos`, distinct from the Avalonia heads' `io.github.hydrarguru.mediatrack`, so installs do not collide. All show the same display name. Change `PRODUCT_BUNDLE_IDENTIFIER` in each target's build settings (or Xcode's General tab); the Info.plist files read it from the build setting.
