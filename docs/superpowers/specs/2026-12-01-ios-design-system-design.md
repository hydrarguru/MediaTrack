# MediaTrack design system (iOS style)

> Visual sections (colors, typography, tab bar, Home and Item detail) are replaced by the [Cinema spec](2026-12-01-cinema-design-system-design.md). Layout, navigation, interaction and accessibility rules still apply.

## Intent

Give MediaTrack one consistent, accessible, responsive look that reads as a proper iOS app, on every platform the Avalonia client runs on (iOS, Android, macOS, Windows, Linux). The design system is written as a platform-neutral spec first, so a later native SwiftUI iOS app can follow the same tokens and rules with Apple's own controls.

## Goals

- One look everywhere, following Apple's Human Interface Guidelines (HIG): grouped lists, navigation bar with large titles, tab bar on phones, sidebar on wide windows, sheets for focused tasks.
- Responsive: every screen works from a 320pt-wide phone to a full desktop window.
- Accessible to WCAG 2.2 AA (see Accessibility).
- Light and dark mode, following the system (already `RequestedThemeVariant="Default"` in `App.axaml`).

## Non-goals

- Browser/WASM client (stays a non-goal; moves to TODO "Later").
- Native SwiftUI iOS app (TODO "Later"; this spec is its starting point).
- Per-platform looks (Material on Android, Fluent on Windows).
- New features. This work covers the existing screens only (Login, Shell, Home, Library, Search, Item detail). Their interactions may change to iOS patterns (sheets, menus, swipe actions, per-tab navigation), but nothing new is added that the API doesn't already support.

## Anti-goals

- An app that looks iOS-like but fails keyboard, screen reader or contrast checks.
- Hard-coded colors, sizes or fonts in views. Views use tokens only.
- A "web page in a window": fixed widths, desktop-only controls (combo boxes everywhere, hover-only affordances) on phones.

## Constraints

- Avalonia 12.2 (`Directory.Packages.props`), shared UI in `src/MediaTrack.Client`, MVVM with CommunityToolkit.Mvvm.
- Avalonia draws its own controls; nothing is native UIKit. The iOS look comes from our own theme.
- TMDB terms (`docs/design.md`): the TMDB logo and notice stay visible in the app. Google Books: "Powered by Google" next to book results stays.
- Apple's SF Pro font and SF Symbols are licensed for Apple platforms only (unverified assumption; check Apple's font and SF Symbols license before deciding). So the shared theme uses Inter (already referenced via `Avalonia.Fonts.Inter`) and an open-licensed icon set.

## Approaches considered

- **A. One Avalonia UI everywhere with a custom iOS-style theme (chosen).** One codebase and one design system. Browser head stays out for now, because Avalonia rates its browser accessibility as partial ([Avalonia accessibility docs](https://docs.avaloniaui.net/docs/app-development/accessibility)).
- **B. Avalonia native heads + separate Blazor web client.** Best web accessibility, but every screen built twice. Rejected: no web client for now.
- **C. Native SwiftUI iOS app.** Truly native, but a third UI. Deferred to later, not rejected; this spec is written so it can reuse the tokens.
- **Per-platform themes** (Fluent on desktop, Material on Android): rejected by the user in favor of one iOS look everywhere, trading some platform familiarity for one theme to maintain.

## Decisions

### Theme structure

- Replace `<FluentTheme />` with a MediaTrack theme: `Themes/Tokens.axaml` (colors, type, spacing, radii as resources with Light/Dark `ThemeDictionaries`) and `Themes/Controls.axaml` (control styles). Builder's call whether to restyle Fluent controls on top of `FluentTheme` or write templates from scratch; restyling is preferred where it reaches the iOS look, since it keeps Fluent's keyboard and automation behavior.
- Views reference tokens through `DynamicResource` so theme switches apply live.

### Color tokens

Semantic names follow UIKit's, so the SwiftUI app maps one-to-one. Values below are UIKit defaults from memory (unverified assumption; verify against the HIG color page before shipping).

| Token | Light | Dark |
|---|---|---|
| `Background` | #FFFFFF | #000000 |
| `GroupedBackground` | #F2F2F7 | #000000 |
| `SecondaryGroupedBackground` (cells, cards) | #FFFFFF | #1C1C1E |
| `Label` | #000000 | #FFFFFF |
| `SecondaryLabel` | #3C3C43 @ 75% (60% fails AA on #F2F2F7) | #EBEBF5 @ 60% |
| `Separator` | #3C3C43 @ 29% | #545458 @ 60% |
| `Accent` (fills, focus ring) | #0066CC | #0066CC |
| `AccentText` | #0066CC | #409CFF |
| `DestructiveText` | #D70015 | #FF6961 |
| `Destructive` | #FF3B30 | #FF453A |

- **Accent:** iOS default blue (#007AFF) is about 4.0:1 on white, below AA's 4.5:1 for normal text (unverified; the contrast test below settles it). Use a darker blue for accent text in light mode (builder picks, must pass 4.5:1) and #0A84FF in dark mode if it passes.
- Status colors (Planned, In progress, Completed, On hold, Dropped) are never the only signal: each status always shows its text label too.

### Typography

Inter at the HIG Dynamic Type "Large" default sizes (pt, from memory; verify against HIG):

| Style | Size / line height | Weight |
|---|---|---|
| LargeTitle | 34 / 41 | Bold |
| Title2 | 22 / 28 | Bold |
| Title3 | 20 / 25 | Semibold |
| Headline | 17 / 22 | Semibold |
| Body | 17 / 22 | Regular |
| Subheadline | 15 / 20 | Regular |
| Footnote | 13 / 18 | Regular |
| Caption | 12 / 16 | Regular |

- Exposed as style classes (`Classes="body"`, `Classes="headline"`, ...) on `TextBlock`. No `FontSize` in views.
- Text must reflow (wrap or truncate with ellipsis) and never clip at 200% text size.

### Spacing, shape, sizes

- 4pt grid: spacing tokens 4, 8, 12, 16, 20, 24, 32.
- Screen margins: 16 on phones, 20 on wide windows.
- Corner radius: 10 for cells/cards/buttons, 6 for cover images, 12 for sheets.
- Minimum hit target 44×44 for every interactive element, including icon buttons and checkboxes.

### Layout and navigation

- **Breakpoint:** one width breakpoint at 700pt of the shell's width (builder's call within 600–768 after testing on a phone in landscape). Implement with Avalonia container queries if available in 12.2 (unverified; verify in Avalonia docs), else a bound `IsCompact` on `ShellViewModel` updated from the shell's size.
- **Narrow (phones):** bottom tab bar with three tabs: Home, Library, Search. Library has a segmented control at the top for Movies / TV / Books / Games. Reason: iOS tab bars hold at most five items and six sections would need a "More" tab; three tabs keep the bar readable with labels.
- **Wide:** sidebar (HIG iPad-style) with Home, a Library group (Movies, TV, Books, Games) and Search. The fixed 200 width in `ShellView.axaml` becomes a token, and the sidebar collapses to the tab bar below the breakpoint.
- **Navigation bar:** each page has a title (LargeTitle on Home/Library/Search, inline Headline on Item detail) and a back button ("‹ Back" with the previous page's name) on Item detail. Replaces the current "← Back" button.
- **TMDB attribution:** sidebar footer on wide; at the bottom of Home on narrow.

### Navigation state (decided by the user: per-tab stacks)

- Each top-level destination (Home, Library, Search) owns its own navigation stack. Opening an item pushes Item detail; Back pops. Switching tabs and back returns to where you were, including an open Item detail.
- One Library page whose media type is a property, set by the segmented control on narrow and by the four sidebar entries on wide. The selected type is remembered for the session.
- Crossing the breakpoint keeps the selected destination, its stack, the Library type and any open sheet: the sidebar entry and the tab + segment are two views of the same state in `ShellViewModel`.
- Reselecting the current tab pops its stack to the root (iOS behavior).
- Replaces today's model where `ShellViewModel` recreates a page on every selection and swaps `CurrentPage` for Item detail.

### Item detail interactions (decided by the user: iOS patterns)

- **Logs:** an "Add log" button opens the log editor in a sheet; tapping a log row (or its Edit action) opens the same sheet with that log. Edit and Delete are swipe actions on touch and also live in a "…" menu on each row, so they work with keyboard and screen readers. Delete asks for confirmation.
- **Scores:** a star control with half steps (0.5–5, matching the stored 1–10), one per criterion, plus a "Clear" action because scores are optional. Keyboard: arrow keys change by half a star. Screen readers read "Story, 3.5 of 5 stars".
- **Status:** a pull-down menu button.
- **Dates:** "Started" and "Finished" rows that open a date picker (sheet on narrow, flyout on wide), each clearable.
- **Episodes:** each row shows a watched toggle and the note's first line; tapping the row opens a small sheet to edit the note and watched date. Replaces the inline 200-wide note box and "Save note" button.
- **Spoilers:** a toggle switch in the log sheet; reviews marked as spoilers stay hidden behind a "Show review" button.

### Components

| Component | Replaces | Notes |
|---|---|---|
| Grouped list / inset cell | Recent logs buttons, episode rows, log list | Rows on `SecondaryGroupedBackground`, separators inset 16, chevron for drill-in |
| Cover card | Library and Home cover buttons | Cover 2:3, radius 6, title Headline (2 lines max), meta Footnote `SecondaryLabel`. Grid columns adapt to width (2 on a 320pt phone, more on wider) instead of fixed 160 width |
| Segmented control | Library type switch, search type `ComboBox` | Max 4–5 segments |
| Menu button (pull-down) | Status filter, sort, "add as" `ComboBox` | Label shows the current value |
| Search field | Search `TextBox` + Search button | Rounded, magnifier icon, clear button, Enter searches |
| Buttons | All buttons | Filled (accent, one per screen), Tinted, Plain (text), Destructive |
| Sheet | Log editor on Item detail | Full-height sheet on narrow, centered dialog on wide |
| Toggle switch | "Contains spoilers" `CheckBox`, episode watched where it reads better | Builder's call per case |
| Inline error banner | Red error `TextBlock`s | Icon + text, announced to screen readers |
| Empty state | "Nothing in progress..." texts | Centered Subheadline + optional action button |

### Accessibility (WCAG 2.2 AA)

- Contrast: text ≥ 4.5:1 (≥ 3:1 for text ≥ 24px regular or ≥ 18.66px bold), UI component boundaries and focus ring ≥ 3:1, in both light and dark.
- Keyboard: every action reachable by Tab/Shift+Tab, arrow keys inside lists and segmented controls, Enter/Space to activate, Escape closes sheets. Visible focus ring (accent, 2pt) on every focusable control.
- Screen readers: `AutomationProperties.Name` on every icon-only control and every cover card (title + year + status). Errors use a live region (`AutomationProperties.LiveSetting`) so they are announced.
- Motion: no essential information conveyed only through animation; keep transitions short and skip them where the platform reports reduced motion (if Avalonia exposes it; unverified).
- Text scaling: type tokens are fixed numbers. Nothing in the app can produce scaled text today, so the rule is structural: no fixed heights on text containers, text wraps or truncates with ellipsis, and headless tests check that each page's text wraps without clipping at 320pt wide. Following the system text size (iOS Dynamic Type) goes into TODO.md as later work.

## Verification

- Unit test that loads the color tokens for Light and Dark and asserts every text/background pair in a fixed list meets its contrast ratio. This catches token edits that break AA.
- ViewModel tests for navigation: per-tab stacks survive tab switches, reselecting a tab pops to root, Library type maps between sidebar entry and tab + segment.
- Avalonia.Headless tests: shell shows the tab bar below the breakpoint and the sidebar above it; every focusable control in each page has an automation name or text content. Existing smoke tests in `tests/MediaTrack.Client.Tests` are updated to the new layout.
- Manual pass on a phone-sized window (320 and 390 wide), a desktop window, and with VoiceOver on macOS. iOS and Android device checks once their tooling is installed (`docs/setup.md`).

## Docs and TODO updates

- `docs/design.md`: UI section points to this spec; "collapses to bottom tabs on phones" updated to the three-tab layout.
- `TODO.md`: replace "Android and iOS polish (bottom tab navigation on phones)" with this work; add "Native SwiftUI iOS app" "Web client (revisit Avalonia Browser accessibility vs. a separate web client)" and "Follow the system text size (iOS Dynamic Type)" under Later.

## Left to the builder

- Exact accent shade (must pass the contrast test).
- Icon set choice (open license, e.g. Lucide; verify license) and how icons are packaged (path geometries as resources).
- Restyle Fluent vs. write templates per control.
- Exact breakpoint within 600–768.
- Order of work across screens.
