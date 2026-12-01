# iOS Design System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give the Avalonia client one accessible, responsive, iOS-style look on every platform, with per-tab navigation and iOS interaction patterns on Item detail.

**Architecture:** A MediaTrack theme (tokens + control styles) layered on `FluentTheme`, so Fluent's keyboard and automation behavior stays. `ShellViewModel` owns one navigation stack per destination (Home, Library, Search) and a compact flag; `ShellView` shows a sidebar above 700pt and a bottom tab bar below. Item detail moves editing into in-page sheets driven by view-model state.

**Tech Stack:** .NET 10, Avalonia 12.2, CommunityToolkit.Mvvm, xUnit v3, Avalonia.Headless.XUnit, CSharpier.

**Spec:** `docs/superpowers/specs/2026-12-01-ios-design-system-design.md`

## Global Constraints

- Views use tokens only: no hard-coded colors, `FontSize`, or font families in `Views/*.axaml`.
- Text contrast ≥ 4.5:1 (≥ 3:1 for text ≥ 24px regular or ≥ 18.66px bold); UI boundaries and focus ring ≥ 3:1; in Light and Dark.
- Every interactive element ≥ 44×44.
- Every icon-only control and every cover card has `AutomationProperties.Name`. Errors use `AutomationProperties.LiveSetting="Assertive"`.
- Keyboard: Tab/Shift+Tab reach every action; Enter/Space activate; arrows move in lists and segmented controls; Escape closes sheets; visible 2pt accent focus ring.
- Font: Inter (`Avalonia.Fonts.Inter`). Icons: an open-licensed set (Lucide, ISC; verify the license before adding, and add its notice to `src/MediaTrack.Client/Assets/ICONS-LICENSE.txt`).
- TMDB logo + notice stay visible (sidebar footer when wide, bottom of Home when compact). "Powered by Google" stays next to book results.
- Breakpoint: compact when shell width < 700.
- Spacing tokens 4, 8, 12, 16, 20, 24, 32; screen margin 16 compact / 20 wide; radius 10 cells/buttons, 6 covers, 12 sheets.
- Type ramp (size / line height / weight): LargeTitle 34/41 Bold, Title2 22/28 Bold, Title3 20/25 Semibold, Headline 17/22 Semibold, Body 17/22 Regular, Subheadline 15/20 Regular, Footnote 13/18 Regular, Caption 12/16 Regular.
- Colors (Light / Dark): Background #FFFFFF/#000000; GroupedBackground #F2F2F7/#000000; SecondaryGroupedBackground #FFFFFF/#1C1C1E; Label #000000/#FFFFFF; SecondaryLabel #993C3C43/#99EBEBF5; Separator #4A3C3C43/#99545458; Destructive #FF3B30/#FF453A; Accent: builder picks, must pass the contrast test. Verify these against Apple's HIG color page in Task 1 and note any change in the spec.
- After code changes: `dotnet csharpier format .`. Before finishing each task: `dotnet csharpier check .`, `dotnet build MediaTrack.Desktop.slnf`, `dotnet test MediaTrack.Desktop.slnf --no-build` (the CI commands in `.github/workflows/ci.yml`).
- No AI attribution in commits. Branch: `feat/ios-design-system` from `main`.

## Review Focus

1. Destructive red as text on GroupedBackground: #FF3B30 on #F2F2F7 likely fails 4.5:1; error banners must use a passing pair. Pinned in Task 1's contrast list.
2. White text on filled accent buttons must pass 4.5:1, not just accent text on white. Pinned in Task 1.
3. Resizing across 700 while a sheet is open must keep the sheet and the item's unsaved editor values. Pinned in Task 4 (`CrossingBreakpointKeepsStacksAndLibraryType`) and Task 7 (`EditorValuesSurviveRebuildingTheView`).
4. Long titles (e.g. 120 characters) at 320 wide must wrap or ellipsize, never push buttons off-screen. Pinned in Task 9.
5. Deleting the log that is open in the sheet must close the sheet and reset the editor. Pinned in Task 7.

---

### Task 0: Branch

- [ ] **Step 1:** `git switch main && git pull && git switch -c feat/ios-design-system`. The spec and this plan are untracked files in the working tree and come along.
- [ ] **Step 2:** Commit them: `git add docs/superpowers && git commit -m "docs: add iOS design system spec and plan"`.

### Task 1: Color and spacing tokens with a contrast test

**Files:**
- Create: `src/MediaTrack.Client/Themes/Tokens.axaml`
- Modify: `src/MediaTrack.Client/App.axaml`, `tests/MediaTrack.Client.Tests/HeadlessSetup.cs` (`TestApp` loads the same theme)
- Test: `tests/MediaTrack.Client.Tests/ContrastTests.cs`

**Interfaces:**
- Produces: `ResourceDictionary` with `ThemeDictionaries` (Light, Dark) holding `Color` resources `BackgroundColor`, `GroupedBackgroundColor`, `SecondaryGroupedBackgroundColor`, `LabelColor`, `SecondaryLabelColor`, `SeparatorColor`, `AccentColor`, `AccentTextColor`, `OnAccentColor`, `DestructiveColor`, `DestructiveTextColor`, and a `…Brush` `SolidColorBrush` for each. Non-themed `Thickness`/`double` resources: `Space4`…`Space32`, `ScreenMarginCompact` (16), `ScreenMarginWide` (20), `RadiusCell` (10), `RadiusCover` (6), `RadiusSheet` (12), `MinHitTarget` (44), `SidebarWidth` (240), `CompactBreakpoint` (700).
- Produces: `App.axaml` styles `<FluentTheme />` followed by `<StyleInclude Source="/Themes/Controls.axaml" />` (Task 2) and resources merging `/Themes/Tokens.axaml`. `TestApp.Initialize` does the same by loading `App.axaml`'s resources and styles.

- [ ] **Step 1: Write the failing test** `ContrastTests.TextPairsMeetAa` as an `[AvaloniaTheory]` over `ThemeVariant.Light` and `ThemeVariant.Dark`. Helper `static double Ratio(Color fg, Color bg)` composites `fg` alpha over `bg` and applies the WCAG relative-luminance formula. Pairs and minimums:

```csharp
(string Fg, string Bg, double Min)[] pairs =
[
    ("LabelColor", "BackgroundColor", 4.5),
    ("LabelColor", "SecondaryGroupedBackgroundColor", 4.5),
    ("SecondaryLabelColor", "BackgroundColor", 4.5),
    ("SecondaryLabelColor", "SecondaryGroupedBackgroundColor", 4.5),
    ("SecondaryLabelColor", "GroupedBackgroundColor", 4.5),
    ("AccentTextColor", "BackgroundColor", 4.5),
    ("AccentTextColor", "SecondaryGroupedBackgroundColor", 4.5),
    ("OnAccentColor", "AccentColor", 4.5),
    ("DestructiveTextColor", "SecondaryGroupedBackgroundColor", 4.5),
    ("DestructiveTextColor", "GroupedBackgroundColor", 4.5),
    ("AccentColor", "BackgroundColor", 3.0), // focus ring and control boundaries
];
```

Resolve each key with `Application.Current!.TryGetResource(key, variant, out var value)` and assert `Ratio(...) >= min` with a message naming the pair and variant.

- [ ] **Step 2:** Run `dotnet test tests/MediaTrack.Client.Tests --filter ContrastTests`. Expected: FAIL (resources not found).
- [ ] **Step 3:** Create `Tokens.axaml` with the Global Constraints values, then pick `AccentColor`, `AccentTextColor`, `DestructiveTextColor` per variant until the test passes. If `SecondaryLabelColor` at 60% alpha fails, darken it (Light) or raise alpha and record the change in the spec's color table.
- [ ] **Step 4:** Run the test. Expected: PASS for both variants. Run the full suite: existing tests still pass.
- [ ] **Step 5:** Commit `feat: add design tokens with a contrast test`.

### Task 2: Typography, buttons, focus ring, banners

**Files:**
- Create: `src/MediaTrack.Client/Themes/Controls.axaml`, `src/MediaTrack.Client/Themes/Icons.axaml`, `src/MediaTrack.Client/Assets/ICONS-LICENSE.txt`
- Test: `tests/MediaTrack.Client.Tests/ThemeTests.cs`

**Interfaces:**
- Produces text classes on `TextBlock`: `largeTitle`, `title2`, `title3`, `headline`, `body`, `subheadline`, `footnote`, `caption`, plus `secondary` (SecondaryLabel brush). Default `TextBlock` = `body`.
- Produces button classes: `filled`, `tinted`, `plain`, `destructive`, `icon` (icon-only, 44×44). All buttons `MinHeight` = `MinHitTarget`, `CornerRadius` = `RadiusCell`.
- Produces focus: `:focus-visible` adorner on all focusable controls, 2pt `AccentBrush`.
- Produces `Border.banner.error` (icon + text, `DestructiveTextBrush`) and `StackPanel.emptyState`.
- Motion: transitions ≤ 200ms and never the only signal. Check whether Avalonia 12.2 exposes the OS reduced-motion setting; if it does, disable transitions when it's on; if not, add "Respect reduced motion" to TODO.md in Task 10.
- Produces `StreamGeometry` icon resources: `IconHome`, `IconLibrary`, `IconSearch`, `IconChevronRight`, `IconChevronLeft`, `IconMore`, `IconStar`, `IconStarHalf`, `IconStarEmpty`, `IconAlert`, `IconClose`, `IconPlus`, `IconCheck`.

- [ ] **Step 1: Write failing tests** in `ThemeTests`:
  - `ButtonsMeetMinimumHitTarget`: a window with one `Button` per class; after `Show()`, each `Bounds.Height >= 44` and the `icon` button `Bounds.Width >= 44`.
  - `TextClassesApplyTheTypeRamp`: `TextBlock` with class `largeTitle` has `FontSize == 34` and `LineHeight == 41`; `footnote` has `13`/`18`.
  - `FilledButtonUsesAccent`: `filled` button's `Background` resolves to the `AccentBrush` instance.
- [ ] **Step 2:** Run them. Expected: FAIL on the assertions.
- [ ] **Step 3:** Write `Controls.axaml` and `Icons.axaml` (Lucide paths; license file added).
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Commit `feat: add typography, button and banner styles`.

### Task 3: Navigation stacks

**Files:**
- Create: `src/MediaTrack.Client/ViewModels/NavigationStack.cs`
- Test: `tests/MediaTrack.Client.Tests/NavigationStackTests.cs`

**Interfaces:**
- Produces: `public sealed partial class NavigationStack(ViewModelBase root) : ObservableObject` with `ViewModelBase Current { get; }`, `bool CanGoBack { get; }`, `void Push(ViewModelBase page)`, `void Pop()` (no-op at root), `void PopToRoot()`. Raises `PropertyChanged` for `Current` and `CanGoBack`.

- [ ] **Step 1: Write failing tests:** `PushShowsThePageAndPopReturns`, `PopAtRootDoesNothing`, `PopToRootDropsEverythingAboveRoot`, `CurrentChangeIsNotified` (count `PropertyChanged` for `Current`).
- [ ] **Step 2:** Run. Expected: FAIL (stub throws `NotImplementedException`; write the stub first so failures are on assertions).
- [ ] **Step 3:** Implement with a `List<ViewModelBase>`.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Commit `feat: add per-destination navigation stack`.

### Task 4: Shell view model with destinations and Library type

**Files:**
- Modify: `src/MediaTrack.Client/ViewModels/ShellViewModel.cs`, `src/MediaTrack.Client/ViewModels/LibraryViewModel.cs`
- Test: `tests/MediaTrack.Client.Tests/ShellViewModelTests.cs` (rewrite), `tests/MediaTrack.Client.Tests/LibraryViewModelTests.cs` (adjust constructor use)

**Interfaces:**
- Consumes: `NavigationStack` (Task 3).
- Produces:
  - `public enum Destination { Home, Library, Search }`
  - `public sealed record SidebarItem(string Name, Destination Destination, MediaType? LibraryType)`; `ShellViewModel.SidebarItems` = Home, Movies, TV, Books, Games, Search (in that order).
  - `ShellViewModel`: `Destination SelectedDestination`, `MediaType LibraryType` (default `Movie`), `SidebarItem? SelectedSidebarItem` (two-way; derived from destination + type), `ViewModelBase CurrentPage` (current of the selected stack), `bool CanGoBack`, `bool IsCompact`, `void Select(Destination d)` (reselecting the selected destination calls `PopToRoot`), `IRelayCommand<Destination> SelectCommand`, `IRelayCommand BackCommand`.
  - `LibraryViewModel.Type` becomes `[ObservableProperty] MediaType Type`; changing it reloads.
  - `ItemDetailViewModel` keeps its `Action back`; the shell passes `() => stack.Pop()` and reloads the page underneath on return.
  - Removes `Section` and `Sections`.

- [ ] **Step 1: Rewrite `ShellViewModelTests`** with:
  - `SidebarListsEveryDestination`: names equal `["Home", "Movies", "TV", "Books", "Games", "Search"]`.
  - `SelectingTheTvSidebarItemShowsLibraryWithTvType`: `SelectedDestination == Library`, `LibraryType == TvShow`, `CurrentPage` is `LibraryViewModel` with `Type == TvShow`.
  - `OpeningALibraryItemPushesDetailAndBackReturns` (port of the existing test; `CanGoBack` true then false, `Same(library, CurrentPage)` after back).
  - `SwitchingTabsKeepsEachStack`: open detail under Library, `Select(Search)`, `Select(Library)` → same `ItemDetailViewModel` instance.
  - `ReselectingTheCurrentTabPopsToRoot`: detail open under Library, `Select(Library)` → `CurrentPage` is the `LibraryViewModel`.
  - `CrossingBreakpointKeepsStacksAndLibraryType`: open detail under Library with type `Book`, toggle `IsCompact` true then false → same detail instance, `LibraryType == Book`, `SelectedSidebarItem.Name == "Books"`.
  - `ChangingLibraryTypeKeepsOneLibraryPage`: `LibraryType = Game` → `CurrentPage` is the same `LibraryViewModel` instance with `Type == Game`.
  - `AppStartsOnHomeAndBackFromDetailReturnsThere` (port).
- [ ] **Step 2:** Run. Expected: FAIL on assertions (add the new members as stubs first).
- [ ] **Step 3:** Implement. One `NavigationStack` per destination, created once in the constructor.
- [ ] **Step 4:** Run the whole suite; fix `LibraryViewModelTests` constructor use.
- [ ] **Step 5:** Commit `feat: keep a navigation stack per destination`.

### Task 5: Responsive shell view

**Files:**
- Modify: `src/MediaTrack.Client/Views/ShellView.axaml`, `ShellView.axaml.cs`
- Create: `src/MediaTrack.Client/Views/TmdbAttribution.axaml(.cs)` (logo `x:Name="TmdbLogo"` + notice, moved from `ShellView`)
- Test: `tests/MediaTrack.Client.Tests/ShellViewSmokeTests.cs`

**Interfaces:**
- Consumes: `ShellViewModel` (Task 4), tokens/styles/icons (Tasks 1–2).
- Produces: named elements `Sidebar`, `TabBar`, `NavigationBar` (title + back button `BackButton`, visible when `CanGoBack`). Tab bar buttons are `RadioButton`s (arrow-key navigation) bound to `SelectCommand`, each with icon + label and `AutomationProperties.Name`.
- Breakpoint: first check the Avalonia 12.2 docs for container queries. If present, switch layouts with a container query at `CompactBreakpoint`. Otherwise set `ShellViewModel.IsCompact` from `ShellView`'s `SizeChanged` (`e.NewSize.Width < 700`). Either way `IsCompact` stays the source of truth for Task 6's attribution.

- [ ] **Step 1: Write failing tests:**
  - `WideWindowShowsSidebarWithTmdbLogo`: `Window { Width = 1024, Height = 768 }` → `Sidebar` effectively visible, `TabBar` not, `TmdbLogo` visible with a `Source`.
  - `NarrowWindowShowsTabBar`: `Width = 390` → `TabBar` visible with three items named Home, Library, Search; `Sidebar` not visible.
  - `BackButtonAppearsOnlyWhenThereIsSomewhereToGoBackTo`.
- [ ] **Step 2:** Run. Expected: FAIL.
- [ ] **Step 3:** Implement the view.
- [ ] **Step 4:** Run. Expected: PASS. Manually run the desktop app and drag the window across 700.
- [ ] **Step 5:** Commit `feat: responsive shell with sidebar and tab bar`.

### Task 6: Home and Library pages

**Files:**
- Modify: `src/MediaTrack.Client/Views/HomeView.axaml`, `LibraryView.axaml`
- Create: `src/MediaTrack.Client/Views/CoverCard.axaml(.cs)` (shared by Home and Library)
- Test: `HomeViewSmokeTests.cs`, new `LibraryViewSmokeTests.cs`

**Interfaces:**
- Consumes: `ShellViewModel.IsCompact`, `ShellViewModel.LibraryType` (segmented control bound to it in compact mode), `TmdbAttribution`.
- Produces: `CoverCard` (`UserControl`, `DataContext` = `LibraryItemViewModel`) with a 2:3 cover, `headline` title (`MaxLines=2`), `footnote secondary` meta, and `AutomationProperties.Name` = `"{Title}, {Year}, {Status}"`. The library grid sets `ItemWidth` so columns = `max(2, floor(available / 160))`. Status filter and sort become menu buttons (`Button` + `MenuFlyout`) whose label shows the current value. Segmented control = `ListBox.segmented` styled in `Controls.axaml`.
- Home: `largeTitle` sections, recent logs as a grouped list, empty states use `StackPanel.emptyState` with the existing copy, `TmdbAttribution` at the bottom when `IsCompact`.

- [ ] **Step 1: Write failing tests:**
  - Update `ShowsInProgressItemsAndEmptyLogHint` to keep its text assertions and assert the card's `AutomationProperties.GetName` == `"Heat, 1995, InProgress"` (use the stub's year).
  - `LibraryGridShowsTwoColumnsAt320`: library view at width 320 with 3 items → first two cards share a `Bounds.Y`, third is lower.
  - `CompactHomeShowsTmdbAttribution`: shell at width 390 on Home → a `TmdbLogo` is visible inside `HomeView`.
- [ ] **Step 2:** Run. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Commit `feat: restyle home and library with cover cards`.

### Task 7: Item detail view model: sheets, delete confirmation, episodes

**Files:**
- Modify: `src/MediaTrack.Client/ViewModels/ItemDetailViewModel.cs`
- Test: `tests/MediaTrack.Client.Tests/ItemDetailViewModelTests.cs`, `TvDetailTests.cs`

**Interfaces:**
- Produces on `ItemDetailViewModel`:
  - `bool IsLogSheetOpen`; `AddLogCommand` (reset editor, open); `EditLogCommand` now also opens; `SaveLogCommand` closes on success; `CancelEditCommand` closes.
  - `LogEntryViewModel? PendingDelete`; `RequestDeleteCommand(LogEntryViewModel)` sets it; `ConfirmDeleteCommand` runs the existing delete and clears it; `CancelDeleteCommand` clears it. Deleting the log being edited closes the sheet.
  - `EpisodeViewModel? EditingEpisode`, `string EpisodeNote`, `DateTime? EpisodeWatchedOn`; `OpenEpisodeCommand(EpisodeViewModel)`, `SaveEpisodeCommand` (calls `api.MarkEpisodeAsync` with `new MarkEpisodeRequest(DateOnly.FromDateTime(EpisodeWatchedOn ?? today), EpisodeNote)`, updates the row, closes), `CloseEpisodeCommand`. Replaces `SaveEpisodeNoteCommand`.
  - `bool IsAnySheetOpen` (log, episode, or pending delete) for the view's Escape handling.

- [ ] **Step 1: Write failing tests:**
  - `AddLogOpensAnEmptySheet`, `EditLogOpensTheSheetWithItsValues`, `SavingClosesTheSheet`, `CancelClosesTheSheetAndResetsTheEditor`.
  - `DeleteAsksFirstAndOnlyDeletesOnConfirm` (stub asserts no DELETE call before confirm).
  - `DeletingTheLogBeingEditedClosesTheSheet`.
  - `SavingAnEpisodeSendsItsNoteAndDate` (stub captures the request body: `watchedOn` = chosen date, `note`).
  - `EditorValuesSurviveRebuildingTheView`: open the sheet, set `Review`, create a new `ItemDetailView` for the same VM → `IsLogSheetOpen` true and `Review` unchanged.
  - Update `TvDetailTests` uses of `SaveEpisodeNoteCommand`.
- [ ] **Step 2:** Run. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Commit `feat: sheet-based log and episode editing`.

### Task 8: Star rating control

**Files:**
- Create: `src/MediaTrack.Client/Controls/StarRating.cs`, template in `Themes/Controls.axaml`
- Test: `tests/MediaTrack.Client.Tests/StarRatingTests.cs`

**Interfaces:**
- Produces: `public sealed class StarRating : TemplatedControl` with styled properties `double? Value` (two-way by default, 0.5 steps, range 0.5–5) and `string Label`. Focusable. Keys: Right/Up +0.5, Left/Down −0.5 (min 0.5), Delete/Backspace clears to null. Pointer: tap on a star's left half sets x.5, right half sets x.0. Automation name `"{Label}, {Value} of 5 stars"` or `"{Label}, not rated"`. Five stars drawn with `IconStar`/`IconStarHalf`/`IconStarEmpty`; the whole control is ≥ 44 tall.
- Consumed by Task 9's log sheet, bound to `ScoreInputViewModel.Stars` (replaces the 11-option `ComboBox`; `ScoreInputViewModel.Options` is removed).

- [ ] **Step 1: Write failing tests:** `ArrowKeysStepByHalf`, `CannotGoBelowHalfOrAboveFive`, `DeleteClears`, `AutomationNameReadsTheValue` (`"Story, 3.5 of 5 stars"`, `"Story, not rated"`).
- [ ] **Step 2:** Run. Expected: FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Commit `feat: add accessible star rating control`.

### Task 9: Item detail, Search and Login views; accessibility sweep

**Files:**
- Modify: `Views/ItemDetailView.axaml(.cs)`, `Views/SearchView.axaml`, `Views/LoginView.axaml`
- Create: `Views/Sheet.axaml(.cs)` (overlay host: full height when compact, centered max width 560 when wide, `RadiusSheet`, Escape closes, focus moves into the sheet on open and back on close)
- Test: `ItemDetailViewSmokeTests.cs`, `SearchViewSmokeTests.cs`, `MainViewSmokeTests.cs`, new `AccessibilityTests.cs`

**Interfaces:**
- Consumes: Task 7 VM members, `StarRating`, `Sheet`, tokens and styles.
- Item detail: inline nav-bar title; status as menu button; Started/Finished rows open `CalendarDatePicker` (flyout when wide, inside a sheet when compact), each with a clear action; logs as a grouped list, each row with a "…" `MenuFlyout` (Edit, Delete) named `"More actions for log from {Dates}"`. Swipe actions: check whether Avalonia 12.2 has a swipe gesture recognizer. If it does, add swipe-left for Edit/Delete. If not, ship the menu only and add "Swipe actions on log rows" to TODO.md. Spoiler reviews keep `IsSpoilerHidden` + "Show review" button.
- Search: rounded search field with `IconSearch` and a clear button (Enter and the button both search), media type as a segmented control, "Add as" as a menu button, result rows as a grouped list, Add as a `tinted` button with name `"Add {Title}"`, "Added" with `IconCheck`. Keep `PoweredByGoogle` and the Google Books `HyperlinkButton`.
- Login: grouped form, `filled` Log in, `plain` Create account; keep `x:Name="ApiUrl"`.

- [ ] **Step 1: Write failing tests:**
  - Keep the existing smoke tests' assertions; update element lookups to the new layout.
  - `AccessibilityTests.EveryFocusableControlHasAName` as an `[AvaloniaTheory]` over Login, Shell (wide and compact), Home, Library, Search (with a book result), Item detail (TV show with episodes, a log, log sheet open). For each `Control` with `Focusable && IsEffectivelyVisible`, assert `AutomationProperties.GetName(c)` is non-empty or its content is a non-empty string or `TextBlock`.
  - `AccessibilityTests.LongTitlesStayOnScreenAt320`: item detail and search result with a 120-character title in a 320-wide window → every visible `Button`'s bounds lie within the window width.
  - `AccessibilityTests.EscapeClosesTheOpenSheet`.
- [ ] **Step 2:** Run. Expected: FAIL.
- [ ] **Step 3:** Implement the views.
- [ ] **Step 4:** Run the full suite. Expected: PASS. Then a manual pass: desktop window at 320, 390 and 1280 wide, Light and Dark, keyboard only, and VoiceOver on macOS across every page. Write down anything that fails.
- [ ] **Step 5:** Commit `feat: iOS-style item detail, search and login`.

### Task 10: Docs, TODO, version

**Files:** `docs/design.md`, `TODO.md`, `CHANGELOG.md`, `Directory.Build.props`

- [ ] **Step 1:** `docs/design.md` UI section: point to the spec, describe the three-tab compact layout, and change "FluentTheme" references to the MediaTrack theme.
- [ ] **Step 2:** `TODO.md`: remove "Android and iOS polish (bottom tab navigation on phones)". Under Later add "Native SwiftUI iOS app (follows docs/superpowers/specs/2026-12-01-ios-design-system-design.md)", "Web client (revisit Avalonia Browser accessibility vs. a separate web client)", "Follow the system text size (iOS Dynamic Type)", and any items deferred in Tasks 5 and 9.
- [ ] **Step 3:** Bump the minor version in `Directory.Build.props` and add a `CHANGELOG.md` entry.
- [ ] **Step 4:** `dotnet csharpier check . && dotnet build MediaTrack.Desktop.slnf && dotnet test MediaTrack.Desktop.slnf --no-build`. Expected: all pass.
- [ ] **Step 5:** Commit `docs: describe the iOS design system and update the roadmap`.
