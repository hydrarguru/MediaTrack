# MediaTrack design system: Cinema

Replaces the visual parts of [the iOS design system spec](2026-12-01-ios-design-system-design.md): colors, typography, the tab bar, Home and Item detail. Its layout, navigation, interaction and accessibility rules still apply unless this spec changes them.

## Intent

The iOS-style theme made MediaTrack look like a prototype: system grays, iOS blue, small covers and text-heavy lists. It looked like no particular app. The user wants a look that belongs to MediaTrack and stays the same on every device, instead of borrowing one platform's style.

The chosen direction is **Cinema**. Cover art carries the design, there's a dark-first palette with one warm accent, and type is bold. The mockups the user picked from are in `.superpowers/brainstorm/13122-1796120539/content/`: `directions.html` (A), `light-variants-v2.html` (L2 and the floating pill).

## Goals

- One look on every platform: the Avalonia client (iOS, Android, macOS, Windows, Linux) and the native SwiftUI app in `ios/`.
- Feels finished: covers are prominent, hierarchy is clear, and the same palette and type ramp are used everywhere.
- Dark and light mode, following the system setting (`RequestedThemeVariant="Default"` stays).
- WCAG 2.2 AA in both modes, as in the iOS spec.

## Non-goals

- New features or API changes. "Next episode", reading progress and wide TMDB backdrops appeared in early mockups but are not part of this work (TV progress is already in TODO "Later").
- Changing navigation structure: sidebar on wide windows, tabs on phones, per-tab stacks and sheets all stay.
- A shared token pipeline between Avalonia and SwiftUI. Values are copied by hand.

## Anti-goals

- A dark mode that looks good while light mode looks washed out. Light mode is designed, not inverted.
- Text over cover art that fails contrast because a cover happens to be bright.
- A floating tab bar that hides the last row of content or overlaps the iPhone home indicator.
- Hard-coded colors or sizes in views. Views use tokens only (unchanged rule).

## Approaches

1. **Restyle on top of FluentTheme (chosen by the user).** Change token values in `Themes/Tokens.axaml`, restyle controls in `Themes/Controls.axaml`, rebuild the shell's tab bar and the Home and Item detail headers. Keeps Fluent's keyboard, focus and automation behavior and all existing view models.
2. **Full custom theme, no Fluent.** Full control, but keyboard, focus and screen-reader behavior has to be rebuilt for no visible gain. Rejected.
3. **Third-party Avalonia theme library.** Fast polish, but it has its own look to fight, which works against the reason for the redesign. Rejected.

## Decisions

### Colors

Token **names stay as they are** in `Tokens.axaml` and `Palette.swift`. Only values change, so views don't need edits for color. Contrast ratios below were computed with the WCAG formula during design. The contrast test is the source of truth.

| Token | Dark | Light |
|---|---|---|
| `Background` | #0E0E11 | #FFFFFF |
| `GroupedBackground` (page) | #0E0E11 | #FFFFFF |
| `SecondaryGroupedBackground` (cells, cards, sidebar) | #1A1A1F | #F5F5F7 |
| `Label` | #F2EFE9 | #111114 |
| `SecondaryLabel` | #A8A4A0 | #5B5B66 |
| `Separator` | #26262C | #ECECF0 |
| `Fill` (progress track, tinted buttons, placeholders) | #2A2A30 | #EFEFF2 |
| `Accent` (filled buttons, focus ring) | #FFB36B | #111114 |
| `OnAccent` | #1A1208 | #FFFFFF |
| `AccentText` (links, selected tab, stars, progress, eyebrows) | #FFB36B | #B24A00 |
| `DestructiveText` | #FF6961 | #C4001A |
| `Destructive` | #FF453A | #C4001A |

- In light mode, primary buttons are near-black and amber is reserved for accents (L2). In dark mode both are amber.
- New tokens for the floating tab bar: `TabBarBackground` (dark `#EB1E1E24`, light `#EBFFFFFF`, 92% opaque), `TabBarSelected` (dark `#29FFB36B`, light `#F6ECE3`), `TabBarEdge` (dark `#14FFFFFF`, light `#0F000000`).
- Computed ratios (all pass AA): Label/Background 16.8 dark, 18.9 light. SecondaryLabel on cells 7.0 dark, 6.2 light. AccentText on cells 9.8 dark, 5.0 light. AccentText on `TabBarSelected` (light) 4.65.
- Tab bar over the worst-case backdrop (white under dark mode, black under light mode), at 92% opacity: SecondaryLabel 5.3 dark, 5.6 light; selected AccentText 5.25 dark. At the 82% first sketched, dark mode failed (3.8), so 92% is the floor. A blur is optional decoration, not what makes it pass. OnAccent/Accent 10.5 dark, 18.9 light.

### Typography

Inter stays. The ramp keeps its sizes, but display styles get heavier and tighter so headings feel like posters:

- `largeTitle` 34/41 and `title2` 22/28: ExtraBold (800), letter spacing −2%.
- `title3` 20/25: Bold (700). Section headings on Home and Item detail use this.
- New `eyebrow` style: 12/16, Bold, all caps, letter spacing +12%, `AccentText`. Used above hero titles ("CONTINUE WATCHING", "MOVIE · 2023").
- Other styles unchanged.

### Shape and depth

- Corner radius: cells and cards 12, covers 8, sheets 16, buttons fully rounded (pill).
- Covers get a soft shadow in light mode (`0 6 16` at 18% black). No shadows in dark mode, where the cover contrast is enough.

### Floating pill tab bar (phones, below the breakpoint)

- A rounded pill centered at the bottom, about 16 above the safe area, sized to its three tabs (Home, Library, Search) with an icon above a caption.
- `TabBarBackground` with a 1px `TabBarEdge` outline and a soft shadow. Use a background blur if Avalonia 12.2 supports it (unverified: check `ExperimentalAcrylicBorder` or similar). If not, the translucent fill alone is fine.
- The selected tab sits in an inner pill of `TabBarSelected` with `AccentText` icon and label.
- Each tab is at least 44×44 and keeps its automation name. Keyboard behavior is unchanged.
- Content scrolls under the pill. Every page gets bottom padding equal to the pill height plus its bottom offset, so the last row can scroll clear of it.
- The pill sits above the iOS home indicator and Android gesture bar (safe-area insets).

### Edge-to-edge (decided by the user)

- On iOS and Android the app draws edge to edge. The Home hero and the Item detail backdrop run behind the status bar.
- Every other page, the back button and sheets get the top safe-area inset as padding. The floating pill gets the bottom inset.
- Today nothing in `src` handles safe areas (no `InsetsManager` or `DisplayEdgeToEdge`). How Avalonia 12.2 exposes them is unverified: check the Avalonia docs before building. The shell is the one place that applies insets, so pages don't each handle them.
- The status bar's icons must stay legible over the cover. Use light icons over the hero and backdrop in both modes, with a short black-to-transparent scrim (about 40% black) across the top so bright covers don't swallow them.

### Wide windows

The sidebar stays. Restyle only: `SecondaryGroupedBackground`, "MediaTrack" wordmark in `title2` ExtraBold, and the selected item as a rounded `Fill` pill with `AccentText`. No floating pill on wide windows.

### Home

- **Hero:** the first item in "In progress" fills the top edge to edge, about 250 tall on phones. The background is that item's cover, scaled to fill and blurred (use a blur effect if Avalonia supports one on images; otherwise unblurred and darker). A gradient runs from transparent to `Background` at the bottom. On top are an eyebrow ("CONTINUE WATCHING", "CONTINUE READING" or "CONTINUE PLAYING", by media type), the title in `largeTitle`, a meta line (type and year) and one filled pill button "Open" that pushes Item detail.
- **Text over the cover:** the gradient reaches fully opaque `Background` before the hero text starts, and the text sits only on that opaque part. That makes the contrast test against `Background` true for any cover. (At a 90% stop, light-mode AccentText over a dark cover fails at 4.3.) The hero grows as tall as it needs to give that opaque runway.
- **No item in progress:** no hero. Show the "Home" large title and the existing empty state instead.
- **In progress:** a horizontal row of the other in-progress covers, 2:3, larger than today (about 110 wide on phones), title under each.
- **Recently logged:** rows with a small cover thumbnail (about 34×50), title in `headline`, and a meta line of type, stars and date.
- The TMDB attribution stays at the bottom on phones.

### Item detail

- **Header:** the item's blurred cover as a backdrop fading to `Background` (same treatment as the Home hero), with the cover itself (about 80 wide, 2:3) bottom-left, and next to it an eyebrow (type and year), the title in `title2` and the creator if present. The back button is drawn over the backdrop and must stay legible: it sits on a small translucent `Background` pill.
- Under the header, status (menu button) and "Add log" are pills in a row.
- Rating, logs, episodes and sheets keep the iOS spec's behavior and get the new colors, radii and type.

### Library and Search

No layout change. They pick up the new tokens, radii, cover shadows and type, plus the floating pill padding.

### SwiftUI app (`ios/`)

- Fix first: `UIColor(hex:)` in `Palette.swift` reads values as RRGGBBAA, but 6-digit values like `0xFFFFFF` are passed in, so they decode wrong (`0x000000` becomes fully transparent). Write every value as 8 digits, alpha last.

- `Palette.swift`: same values as the table above, same token names.
- `TypeRamp.swift`: same weights and the `eyebrow` style. Use SF Pro there (Apple's own font on Apple's platform), or Inter if bundled. Builder's call; Inter keeps it identical to the Avalonia client.
- `MainTabView.swift`: the deployment target is iOS 17 (`IPHONEOS_DEPLOYMENT_TARGET = 17.0` in `project.pbxproj`), so draw a custom floating pill tab bar over the `TabView` and hide the system bar.
- Home and Item detail heroes as above.

### Accessibility

- Contrast: every text/background pair in the table goes into `ContrastTests.cs` (exists in `tests/MediaTrack.Client.Tests`) for both modes, including AccentText on `TabBarSelected`, and the tab bar pairs blended against the worst-case backdrop (white in dark mode, black in light mode).
- The hero and the Item detail backdrop are decorative: the cover image gets no automation name, and the "Open" button's automation name includes the title ("Open Severance").
- Focus ring: `Accent` 2pt, which is near-black in light mode (18.9:1 on white) and amber in dark mode.

## Verification

- `ContrastTests` updated to the new pairs, failing first on the old values.
- Headless tests: the pill tab bar shows below the breakpoint and the sidebar shows above it (existing `ShellViewSmokeTests`). Home shows a hero when something is in progress and none when nothing is. The last item in a page can scroll above the pill.
- Existing view model, navigation and accessibility tests still pass.
- Manual pass in both modes on a 320- and 390-wide window and a desktop window, plus the SwiftUI app in the simulator in both modes.

## Docs and TODO updates

- `docs/design.md` UI section: "one Cinema look on every platform", pointing to this spec.
- Mark the visual sections of the iOS spec as replaced by this one (one line at the top).
- `TODO.md` Later: "Wide TMDB backdrops for heroes" and "Next-episode action on the Home hero".

## Left to the builder

- Blur on the hero cover: how, or a darker unblurred fallback if Avalonia 12.2 has no image blur.
- Whether the tab bar background blur is possible.
- Exact hero height and cover sizes within the sketch.
- Whether `Avalonia.Fonts.Inter` ships the ExtraBold weight (unverified). If not, use Bold.
- SF Pro or Inter in the SwiftUI app.
- Order of work across screens.
