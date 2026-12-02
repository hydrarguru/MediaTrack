# Cinema Design System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the iOS-style look with the Cinema look (dark-first, cover-led, floating pill tab bar, edge-to-edge heroes) in the Avalonia client and the SwiftUI app.

**Architecture:** Token values change in place (names stay), control styles are restyled on top of FluentTheme, the shell gains a floating pill tab bar and safe-area handling, and Home and Item detail get cover heroes. The SwiftUI app gets the same values by hand.

**Tech Stack:** Avalonia 12.2 + FluentTheme, CommunityToolkit.Mvvm, xUnit + Avalonia.Headless; SwiftUI (iOS 17), XCTest.

**Spec:** `docs/superpowers/specs/2026-12-01-cinema-design-system-design.md`

## Global Constraints

- Token names in `Tokens.axaml` and `Palette.swift` stay. Only values change, plus the new `TabBarBackground`, `TabBarSelected` and `TabBarEdge`.
- Views use tokens only: no hard-coded colors, sizes or fonts.
- Text contrast ≥ 4.5:1 in both modes, and UI boundaries and focus ring ≥ 3:1.
- Hit targets ≥ 44×44. Every icon-only control and every cover card has an automation name.
- Heading weight: `Avalonia.Fonts.Inter` 12.2.0 ships Thin, Light, Regular, Medium, SemiBold and Bold only, with no ExtraBold (checked in `~/.nuget/packages/avalonia.fonts.inter/12.2.0`). Use **Bold** where the spec says 800.
- No new features or API changes.
- Formatting: `dotnet csharpier format .` before each commit. CI runs `dotnet csharpier check .`.
- SemVer: this is a visual redesign, so bump `Directory.Build.props` `<Version>` from `0.1.0` to `0.2.0` in Task 8.

## Verified platform facts (Avalonia 12.2.0)

- Safe areas: `TopLevel.InsetsManager` (`IInsetsManager?`, null on desktop and headless) with `DisplayEdgeToEdgePreference` (bool), `SafeAreaPadding` (`Thickness`) and the `SafeAreaChanged` event (`SafeAreaChangedArgs.SafeAreaPadding`). Source: `Avalonia.Controls.xml` in the 12.2.0 package.
- Blur: `Visual.Effect` and `BlurEffect` (`Radius`) exist in `Avalonia.Base.dll` 12.2.0. `ExperimentalAcrylicBorder` blurs the window backdrop, not in-app content, so the tab bar uses its 92% fill with no blur.

## Review Focus

1. **Item without a cover (`CoverUrl` null, or a failed load):** the hero and backdrop show `Fill` with the gradient, and the text is still readable. Test in Task 5.
2. **Long titles in the hero** (for example "Dune: Part Two – Extended Edition Director's Cut"): wrap to at most 3 lines with an ellipsis and don't push the "Open" button off screen. Test in Task 5.
3. **Crossing the breakpoint with Item detail open:** the back button stays visible and reachable over the backdrop on both sides of 700. Test in Task 6.
4. **Switching theme while running:** the pill, hero gradient and cover shadows follow the theme live (`DynamicResource` only). Test in Task 3.
5. **Last row under the pill:** on a 390×700 window the last Recently logged row can scroll fully above the pill. Test in Task 4.

---

### Task 0: Branch and docs

**Files:**
- Commit: `docs/superpowers/specs/2026-12-01-cinema-design-system-design.md`, this plan, `.gitignore` (`.superpowers/` line)

- [ ] **Step 1:** `git switch -c feat/cinema-design-system main`. The spec, the plan and `.gitignore` are uncommitted on `feat/compose-api` and carry over.
- [ ] **Step 2:** Commit them: `git commit -m "docs: add Cinema design system spec and plan"`.

---

### Task 1: Cinema palette

**Files:**
- Modify: `src/MediaTrack.Client/Themes/Tokens.axaml` (both `ThemeDictionaries`)
- Test: `tests/MediaTrack.Client.Tests/ContrastTests.cs`

**Interfaces:**
- Produces: color keys `TabBarBackgroundColor`, `TabBarSelectedColor` and `TabBarEdgeColor`, and brushes `TabBarBackgroundBrush`, `TabBarSelectedBrush` and `TabBarEdgeBrush`. All existing keys keep their names.

- [ ] **Step 1: Write the failing tests** in `ContrastTests.cs`:

```csharp
[AvaloniaTheory]
[InlineData("Light", "#FFFFFF", "#111114", "#B24A00")]
[InlineData("Dark", "#0E0E11", "#F2EFE9", "#FFB36B")]
public void PaletteMatchesCinemaSpec(string variant, string background, string label, string accentText)
{
    var v = variant == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
    Assert.Equal(Color.Parse(background), Resolve("BackgroundColor", v));
    Assert.Equal(Color.Parse(label), Resolve("LabelColor", v));
    Assert.Equal(Color.Parse(accentText), Resolve("AccentTextColor", v));
}

[AvaloniaTheory]
[InlineData("Light", "#000000")]
[InlineData("Dark", "#FFFFFF")]
public void TabBarTextMeetsAaOverWorstCaseBackdrop(string variant, string backdrop)
{
    var v = variant == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
    var bar = Over(Resolve("TabBarBackgroundColor", v), Color.Parse(backdrop));
    var selected = Over(Resolve("TabBarSelectedColor", v), bar);
    Assert.True(Ratio(Resolve("SecondaryLabelColor", v), bar) >= 4.5);
    Assert.True(Ratio(Resolve("AccentTextColor", v), selected) >= 4.5);
}
```

Also add `("AccentColor", "SecondaryGroupedBackgroundColor", 3.0)` to `Pairs` (focus ring on cells).

- [ ] **Step 2:** Run `dotnet test tests/MediaTrack.Client.Tests --filter "FullyQualifiedName~ContrastTests"`. Expected: FAIL on `PaletteMatchesCinemaSpec` (old values) and "Missing resource TabBarBackgroundColor".
- [ ] **Step 3:** Set every value from the spec's color table and the three `TabBar*` tokens (dark `#EB1E1E24` / `#29FFB36B` / `#14FFFFFF`, light `#EBFFFFFF` / `#F6ECE3` / `#0F000000`). Add the three brushes next to the others.
- [ ] **Step 4:** Run the same command. Expected: PASS, including the existing `TintedButtonTextMeetsAa`. If that one fails in light mode, darken `FillColor` (light) rather than changing `AccentText`, and note it in the commit.
- [ ] **Step 5:** `git commit -m "feat: Cinema color palette for dark and light"`

---

### Task 2: Type, shape and depth

**Files:**
- Modify: `src/MediaTrack.Client/Themes/Tokens.axaml` (radii), `src/MediaTrack.Client/Themes/Controls.axaml` (type ramp, buttons, covers)
- Modify: `src/MediaTrack.Client/Views/CoverCard.axaml` (cover frame gets `Classes="cover"`)
- Test: `tests/MediaTrack.Client.Tests/ThemeTests.cs`

**Interfaces:**
- Produces: style classes `TextBlock.eyebrow` and `Border.cover`. Radii: `RadiusCell` 12, `RadiusCover` 8, `RadiusSheet` 16. New token `RadiusPill` = 999.

- [ ] **Step 1: Write the failing tests** in `ThemeTests.cs`:
  - `EyebrowIsSmallBoldAccent`: a `TextBlock.eyebrow` has `FontSize` 12, `LineHeight` 16, `FontWeight.Bold`, and `Foreground` is the `AccentTextBrush` resource (`Assert.Same`).
  - `DisplayTitlesAreBoldAndTight`: `largeTitle` and `title2` have `FontWeight.Bold` and `LetterSpacing` < 0; `title3` is `Bold`.
  - `ButtonsArePills`: `filled` and `tinted` buttons have `CornerRadius == new CornerRadius(999)`.
  - `CoverHasShadowOnlyInLight`: a `Border.cover` in a window with `RequestedThemeVariant = Light` has a non-empty `BoxShadow`; with `Dark`, `BoxShadow` is empty.
- [ ] **Step 2:** Run `dotnet test tests/MediaTrack.Client.Tests --filter "FullyQualifiedName~ThemeTests"`. Expected: the 4 new tests FAIL on assertions.
- [ ] **Step 3:** Implement the type changes: `LetterSpacing` -0.68 on `largeTitle` and -0.44 on `title2` (−2% of size), Bold weights, and `eyebrow` 12/16 Bold with `LetterSpacing` 1.44 and `AccentTextBrush`. Avalonia has no text-transform, so view models supply eyebrow text already uppercased (Tasks 5 and 6). Set button `CornerRadius` to `RadiusPill` for `filled` and `tinted`. Add `CoverShadow` to the `ThemeDictionaries` (light `0 6 16 0 #2E000000`, dark `0 0 0 0 Transparent`), and set `Border.cover` `BoxShadow` from it, with `CornerRadius` `RadiusCover`. Note: `ClipToBounds` on the same `Border` clips its own shadow, so wrap it with an outer `Border.cover` (shadow) and an inner clipping `Border`.
- [ ] **Step 4:** Run the same command. Expected: PASS (all `ThemeTests`, including `TextClassesApplyTheTypeRamp`).
- [ ] **Step 5:** `git commit -m "feat: Cinema type ramp, pill buttons and cover shadows"`

---

### Task 3: Floating pill tab bar

**Files:**
- Modify: `src/MediaTrack.Client/Views/ShellView.axaml` (the `TabBar` moves from grid row 1 into an overlay over the content), `src/MediaTrack.Client/Themes/Controls.axaml` (`RadioButton.tab`, new `Border.tabBar`)
- Modify: `src/MediaTrack.Client/Themes/Tokens.axaml`: `TabBarHeight` 54, `TabBarOffset` 16, `TabBarClearance` 86 (height + offset + 16 breathing room)
- Test: `tests/MediaTrack.Client.Tests/ShellViewSmokeTests.cs`

**Interfaces:**
- Produces: `Border` named `TabBar` with class `tabBar` (existing tests find it by name), and the `TabBarClearance` resource (Task 4 uses it).

- [ ] **Step 1: Write the failing tests:**
  - `NarrowTabBarFloatsAsCenteredPill`: at 390 wide, `TabBar.HorizontalAlignment == Center`, `TabBar.Bounds.Width < 390`, `TabBar.CornerRadius.TopLeft >= TabBar.Bounds.Height / 2`, and `TabBar.Bounds.Bottom <= window.Bounds.Height - 16`.
  - `SelectedTabUsesSelectedPill`: the checked `RadioButton.tab`'s `ContentPresenter#PART_ContentPresenter` `Background` is the `TabBarSelectedBrush` resource, and unchecked ones are transparent.
  - `TabBarFollowsThemeLive` (Review Focus 4): resolve `TabBar.Background` as `ISolidColorBrush`, switch `Application.Current.RequestedThemeVariant` from Light to Dark, call `window.UpdateLayout()`, and assert the color changed to dark `TabBarBackgroundColor`.
- [ ] **Step 2:** Run `dotnet test tests/MediaTrack.Client.Tests --filter "FullyQualifiedName~ShellViewSmokeTests"`. Expected: the new tests FAIL, and `NarrowWindowShowsTabBar` still passes.
- [ ] **Step 3:** In `ShellView.axaml`, drop `RowDefinitions`. Put the content `DockPanel` and the `TabBar` in one cell (a `Panel` in column 1, `ColumnSpan` 2 for compact), with the `TabBar` `VerticalAlignment="Bottom"`, `HorizontalAlignment="Center"` and `Margin` bottom `TabBarOffset`. Replace the `UniformGrid` with a horizontal `StackPanel` (spacing 2) and set `Border.tabBar` to background `TabBarBackgroundBrush`, a 1px `TabBarEdgeBrush` border, `RadiusPill`, padding 5, and `BoxShadow` `0 8 24 0 #38000000`. Restyle `RadioButton.tab`: `MinWidth` 70, `MinHeight` 44, pill `ContentPresenter` with `TabBarSelectedBrush` when checked.
- [ ] **Step 4:** Run the same command. Expected: PASS.
- [ ] **Step 5:** `git commit -m "feat: floating pill tab bar on phones"`

---

### Task 4: Edge-to-edge and safe areas

**Files:**
- Modify: `src/MediaTrack.Client/Views/ShellView.axaml` and `ShellView.axaml.cs` (insets), `src/MediaTrack.Client/ViewModels/ShellViewModel.cs`
- Modify: `src/MediaTrack.Client/ViewModels/ViewModelBase.cs` (new virtual property)
- Test: `tests/MediaTrack.Client.Tests/ShellViewModelTests.cs`, `ShellViewSmokeTests.cs`

**Interfaces:**
- Produces: `public virtual bool ExtendsUnderStatusBar => false;` on `ViewModelBase`. `HomeViewModel` overrides it to `Hero is not null` (Task 5), and `ItemDetailViewModel` overrides it to `true` (Task 6). Both raise `OnPropertyChanged(nameof(ExtendsUnderStatusBar))` when it can change.
- Produces: `ShellViewModel.SafeArea` (`Thickness`, observable, default `0`) and `ShellViewModel.PageMargin` (`Thickness`, computed), which is the screen margin (16 compact, 20 wide) plus `SafeArea.Top` on top unless `CurrentPage.ExtendsUnderStatusBar`, and bottom `TabBarClearance + SafeArea.Bottom` when compact, else 20. `PageMargin` raises changes when `IsCompact`, `SafeArea`, `CurrentPage` or the current page's `ExtendsUnderStatusBar` change.

- [ ] **Step 1: Write the failing tests** in `ShellViewModelTests.cs`:
  - `PageMarginAddsTopInsetForOrdinaryPages`: `SafeArea = new Thickness(0, 47, 0, 34)`, `IsCompact = true`, Library selected → `PageMargin.Top == 16 + 47` and `PageMargin.Bottom == 86 + 34`.
  - `PageMarginSkipsTopInsetUnderAHero`: the same with a page whose `ExtendsUnderStatusBar` is true → `PageMargin.Top == 0`.
  - `WidePageMarginHasNoTabBarClearance`: `IsCompact = false` → `PageMargin.Bottom == 20`.
- [ ] **Step 2:** Run `dotnet test tests/MediaTrack.Client.Tests --filter "FullyQualifiedName~ShellViewModelTests"`. Expected: FAIL (compile errors first are fine; the step is done when the assertions run and fail).
- [ ] **Step 3:** Implement the properties. Hard-coded 16, 20 and 86 in the view model mirror `ScreenMarginCompact`, `ScreenMarginWide` and `TabBarClearance`. Keep them in one `private const` block, so a token change has two places to update, and add the test assertions above as the guard. In `ShellView.axaml.cs` `OnAttachedToVisualTree`: `if (TopLevel.GetTopLevel(this)?.InsetsManager is { } insets) { insets.DisplayEdgeToEdgePreference = true; vm.SafeArea = insets.SafeAreaPadding; insets.SafeAreaChanged += (_, e) => vm.SafeArea = e.SafeAreaPadding; }` (unsubscribe in `OnDetachedFromVisualTree`). Bind `ContentControl#Page` `Margin` to `PageMargin` and delete the two margin styles. Offset the `TabBar` bottom margin by `SafeArea.Bottom` (bind via a `ShellViewModel.TabBarMargin` `Thickness`). Status bar icons must be light over heroes: `Avalonia.Controls.Platform.SystemBarTheme` exists in 12.2 but how to set it is unverified, so check the Avalonia docs. If it can't be set, the hero's top scrim carries it. Make `NavigationBar` an overlay at the top of the content panel with `Margin` top = `SafeArea.Top`, and put the back button on a translucent `BackgroundBrush` pill (`Opacity` 0.85 on the pill's background, not on the text).
- [ ] **Step 4: Write the failing smoke test** in `ShellViewSmokeTests.cs`: `LastRowScrollsAbovePill` (Review Focus 5). Show the shell at 390×700 with a stub `/api/home` of 8 recent logs, scroll the Home `ScrollViewer` to the end, and assert the last `Button.cell`'s bottom (translated to window coordinates) ≤ `TabBar` top.
- [ ] **Step 5:** Run `dotnet test tests/MediaTrack.Client.Tests`. Expected: all PASS.
- [ ] **Step 6:** `git commit -m "feat: draw edge to edge and apply safe areas in the shell"`

---

### Task 5: Home hero

**Files:**
- Modify: `src/MediaTrack.Client/ViewModels/HomeViewModel.cs`, `src/MediaTrack.Client/Views/HomeView.axaml`
- Create: `src/MediaTrack.Client/Views/Hero.axaml` (+ `.axaml.cs`), the shared backdrop (blurred cover, bottom gradient to `Background`, 40% black top scrim) used by Tasks 5 and 6
- Test: `tests/MediaTrack.Client.Tests/HomeViewModelTests.cs`, `HomeViewSmokeTests.cs`

**Interfaces:**
- Consumes: `ViewModelBase.ExtendsUnderStatusBar` (Task 4), `TextBlock.eyebrow` and `Border.cover` (Task 2).
- Produces on `HomeViewModel`: `LibraryItemViewModel? Hero`, `ObservableCollection<LibraryItemViewModel> InProgress` (now **excludes** the hero), and `override ExtendsUnderStatusBar => Hero is not null`.
- Produces on `LibraryItemViewModel`: `string HeroEyebrow` ("CONTINUE WATCHING" for `Movie` and `TvShow`, "CONTINUE READING" for `Book`, "CONTINUE PLAYING" for `Game`), and `string OpenName` = `$"Open {Entry.Item.Title}"`.
- Produces on `RecentLogViewModel`: `Bitmap? Cover` plus `LoadCoverCommand` (same pattern as `LibraryItemViewModel`), and `string Meta` = `"{type} · ★ {stars:0.0} · {finished:MMM d}"`, dropping missing parts.
- `Hero` control: `Hero.Source` (`Bitmap?`) and a `Content` slot for the overlay text. It bleeds past the page's horizontal margin with negative margins from the tokens `HeroBleedCompact` (`-16,0`) and `HeroBleedWide` (`-20,0`).

- [ ] **Step 1: Write the failing tests** (`HomeViewModelTests.cs`):
  - `FirstInProgressItemBecomesHero`: home with Heat and Severance in progress → `Hero.Entry.Item.Title == "Heat"`, `InProgress` holds only Severance, and `ExtendsUnderStatusBar` is true.
  - `NoHeroWhenNothingInProgress` → `Hero` is null and `ExtendsUnderStatusBar` is false.
  - `HeroEyebrowFollowsMediaType` as a theory: `Movie` → "CONTINUE WATCHING", `TvShow` → "CONTINUE WATCHING", `Book` → "CONTINUE READING", `Game` → "CONTINUE PLAYING".
  - `RecentLogMetaJoinsTypeStarsAndDate`: a movie with 4.5 stars finished 2026-11-28 → "Movie · ★ 4.5 · Nov 28". With no stars → "Movie · Nov 28".
- [ ] **Step 2: Write the failing smoke tests** (`HomeViewSmokeTests.cs`), updating `ShowsInProgressItemsAndEmptyLogHint` to the new layout:
  - `HeroShowsOpenButton`: a `Button` with automation name "Open Heat" exists, and the visible texts contain "CONTINUE WATCHING" and "Heat".
  - `HeroWithoutCoverStaysReadable` (Review Focus 1): with `coverUrl` null, the hero's backdrop `Image.Source` is null and the hero `Border` background is the `FillBrush` resource.
  - `LongHeroTitleWrapsToThreeLines` (Review Focus 2): with a 60-character title at 320 wide, the hero title has `MaxLines == 3` and the "Open" button's bounds lie inside the hero's bounds.
  - `EmptyHomeShowsLargeTitle`: with nothing in progress, the text "Home" is visible and no "Open …" button exists.
- [ ] **Step 3:** Run `dotnet test tests/MediaTrack.Client.Tests --filter "FullyQualifiedName~Home"`. Expected: new tests FAIL on assertions.
- [ ] **Step 4:** Implement the view model members above. In `Hero.axaml`, use the cover with `Stretch="UniformToFill"` and `Effect` `BlurEffect Radius="30"`, a `LinearGradientBrush` overlay from transparent at the top to `Background` at 70% height that stays fully opaque below, and a top scrim from `#66000000` to transparent over the first 100. The backdrop `Image` is decorative: `AutomationProperties.AccessibilityView="Raw"`. Text sits in the opaque bottom part: eyebrow, `largeTitle` (`MaxLines` 3, ellipsis), a meta line in `secondary`, and a `filled` "Open" button bound to `OpenCommand` with the entry. Height is `MinHeight` 250, growing with content. In `HomeView.axaml`: hero (when `Hero` is not null) or the "Home" `largeTitle`, then "In progress" as a row of 110-wide `CoverCard`s, then "Recently logged" rows with a 34×50 `Border.cover` thumbnail, `headline` title and `Meta`.
- [ ] **Step 5:** Run `dotnet test tests/MediaTrack.Client.Tests`. Expected: all PASS.
- [ ] **Step 6:** `git commit -m "feat: cover hero and thumbnails on Home"`

---

### Task 6: Item detail header

**Files:**
- Modify: `src/MediaTrack.Client/ViewModels/ItemDetailViewModel.cs`, `src/MediaTrack.Client/Views/ItemDetailView.axaml` (header block at the top of `Page`, and the "Add log" button moves from the Logs heading into the header row)
- Test: `tests/MediaTrack.Client.Tests/ItemDetailViewModelTests.cs`, `ItemDetailViewSmokeTests.cs`, `ShellViewSmokeTests.cs`

**Interfaces:**
- Consumes: `Hero` control (Task 5), `ExtendsUnderStatusBar` (Task 4).
- Produces on `ItemDetailViewModel`: `string Eyebrow` (`$"{Labels.For(type)} · {year}"` uppercased, without the year part when it's null, so "MOVIE · 2000" or "TV SHOW") and `override ExtendsUnderStatusBar => true`.

- [ ] **Step 1: Write the failing tests:**
  - `EyebrowShowsTypeAndYear` (view model): Heat 2000 → "MOVIE · 2000". A book with no year → "BOOK".
  - `HeaderShowsCoverTitleAndPills` (smoke): visible texts contain "MOVIE · 2000" and "Heat". A `ComboBox` named by automation "Status" and a `Button` "Add log" are both visible and share a parent `StackPanel`.
  - `BackButtonStaysReachableAcrossBreakpoint` (Review Focus 3, shell smoke): open Heat at 1024 wide, resize to 390, then `UpdateLayout`. `BackButton.IsEffectivelyVisible` is true and its bounds intersect the window. Resize back to 1024 and it's still true.
- [ ] **Step 2:** Run `dotnet test tests/MediaTrack.Client.Tests --filter "FullyQualifiedName~ItemDetail|FullyQualifiedName~ShellView"`. Expected: new tests FAIL.
- [ ] **Step 3:** Implement: `Hero` with the item's cover, then over its opaque bottom an 80-wide `Border.cover` with the cover, and next to it `Eyebrow`, `title2` title and the creator in `secondary`. Below that, a horizontal row of the existing Status `ComboBox` (restyled with `RadiusPill`) and the "Add log" `tinted` button. The rest of the page keeps its behavior.
- [ ] **Step 4:** Run `dotnet test tests/MediaTrack.Client.Tests`. Expected: all PASS.
- [ ] **Step 5:** `git commit -m "feat: cover backdrop header on item detail"`

---

### Task 7: Sidebar, Library, Search and sheets restyle

**Files:**
- Modify: `src/MediaTrack.Client/Views/ShellView.axaml` (sidebar wordmark and selected pill), `LibraryView.axaml`, `SearchView.axaml`, `ItemDetailView.axaml` (sheet uses `RadiusSheet`, already a token), `Themes/Controls.axaml` (segmented control and cells with the new radii)
- Test: `tests/MediaTrack.Client.Tests/AccessibilityTests.cs` (existing; must stay green)

- [ ] **Step 1: Write the failing test** `SidebarSelectionIsAccentPill` (`ShellViewSmokeTests`): at 1024, the selected `ListBoxItem`'s presenter `Background` is the `FillBrush` resource, its `Foreground` is the `AccentTextBrush` resource, and its `CornerRadius` is `RadiusPill`.
- [ ] **Step 2:** Run it. Expected: FAIL on `CornerRadius`.
- [ ] **Step 3:** Restyle: sidebar "MediaTrack" wordmark in `title2`, selected item in `RadiusPill`, segmented control corners to `RadiusPill`, and Library and Search covers wrapped in `Border.cover`. No layout changes.
- [ ] **Step 4:** Run `dotnet test tests/MediaTrack.Client.Tests`. Expected: all PASS, including `AccessibilityTests`.
- [ ] **Step 5:** `git commit -m "feat: restyle sidebar, library and search for Cinema"`

---

### Task 8: Docs, version and manual check

**Files:**
- Modify: `docs/design.md` (UI paragraph), `docs/superpowers/specs/2026-12-01-ios-design-system-design.md` (one line at the top: "Visual sections are replaced by the Cinema spec"), `TODO.md`, `CHANGELOG.md`, `Directory.Build.props`

- [ ] **Step 1:** In `docs/design.md`, change the UI paragraph to say there's one Cinema look on every platform, link the Cinema spec, and mention the floating pill tab bar on phones.
- [ ] **Step 2:** In `TODO.md`, under Later, add "Wide TMDB backdrops for heroes" and "Next-episode action on the Home hero". Change roadmap item 1 to "Check the Cinema design on devices: safe areas under the pill and hero, VoiceOver and TalkBack passes".
- [ ] **Step 3:** In `CHANGELOG.md`, add a `### Changed` entry: "Cinema design: cover-led Home and item detail heroes, dark and light palettes, floating pill tab bar, edge-to-edge on phones". Bump `<Version>` to `0.2.0`.
- [ ] **Step 4:** Run `dotnet csharpier check . && dotnet build MediaTrack.Desktop.slnf -warnaserror && dotnet test`. Expected: all green.
- [ ] **Step 5:** Manual: run the desktop head at 320, 390 and 1280 wide in both system themes. Check the hero with and without a cover, the pill over scrolled covers, and focus rings in both modes. Report any check you couldn't do (such as iOS or Android devices) as a verification gap.
- [ ] **Step 6:** `git commit -m "docs: describe the Cinema design and bump to 0.2.0"`

---

## Part B: SwiftUI app

The SwiftUI app lives on `feat/native-ios-scaffold` (commit `01cc2c4`), not on `main`. Start Part B only after that branch is merged into `main`. Then branch `feat/cinema-ios` from `main`. Tests run with `xcodebuild test -project ios/MediaTrack.xcodeproj -scheme MediaTrack -destination 'platform=iOS Simulator,name=iPhone 16'` (if that simulator isn't installed, choose one from `xcrun simctl list devices available`).

Font call for this part: SF Pro (the system font) with the same weights. The scaffold already uses system fonts in `TypeRamp.swift`, and Apple's own font is the native choice on Apple's platform.

### Task 9: Palette fix and Cinema values

**Files:**
- Modify: `ios/MediaTrack/DesignSystem/Palette.swift`
- Create: `ios/MediaTrackTests/PaletteTests.swift`

**Interfaces:**
- Produces: `UIColor(hex: UInt32)` becomes `internal` (was `fileprivate`) so tests can reach it, and still reads RRGGBBAA. New `Palette.tabBarBackground`, `Palette.tabBarSelected` and `Palette.tabBarEdge`.

- [ ] **Step 1: Write the failing tests:**
  - `testHexReadsRGBA`: `UIColor(hex: 0x0E0E11FF)` has RGBA components (0x0E/255, 0x0E/255, 0x11/255, 1).
  - `testBackgroundResolvesPerMode`: `UIColor(Palette.background).resolvedColor(with: UITraitCollection(userInterfaceStyle: .dark))` equals `UIColor(hex: 0x0E0E11FF)`, and `.light` equals `UIColor(hex: 0xFFFFFFFF)`.
- [ ] **Step 2:** Run the tests. Expected: `testBackgroundResolvesPerMode` FAILS (the old value `0xFFFFFF` decodes as transparent cyan).
- [ ] **Step 3:** Rewrite every value as 8-digit RRGGBBAA from the spec's color table, and add the three `tabBar*` colors.
- [ ] **Step 4:** Run the tests. Expected: PASS.
- [ ] **Step 5:** `git commit -m "fix: decode palette colors as RGBA and switch to Cinema values"`

### Task 10: Type, metrics and covers

**Files:**
- Modify: `ios/MediaTrack/DesignSystem/TypeRamp.swift`, `Metrics.swift`, `Components/CoverImage.swift`

- [ ] **Step 1:** In `TypeRamp`, make `largeTitle` and `title2` heavy-bold (`.weight(.heavy)` matches the spec's 800, since SF has it) and `title3` `.bold`, and add `eyebrow = Font.caption.weight(.bold)`. Callers apply `.textCase(.uppercase).tracking(1.44)` through a small `Text.eyebrow()` modifier in `TypeRamp.swift`.
- [ ] **Step 2:** In `Metrics`, set `radiusCell` 12, `radiusCover` 8 and `radiusSheet` 16, and add `tabBarHeight` 54, `tabBarOffset` 16 and `heroMinHeight` 250.
- [ ] **Step 3:** `CoverImage` gets `.shadow(color: .black.opacity(0.18), radius: 8, y: 6)` in light mode only (`@Environment(\.colorScheme)`).
- [ ] **Step 4:** Build and run the existing tests. Expected: PASS. These are visual-only values with no logic to test.
- [ ] **Step 5:** `git commit -m "feat: Cinema type, radii and cover shadows on iOS"`

### Task 11: Floating pill tab bar

**Files:**
- Modify: `ios/MediaTrack/App/MainTabView.swift`
- Create: `ios/MediaTrack/DesignSystem/Components/PillTabBar.swift`

**Interfaces:**
- Produces: `struct PillTabBar: View { @Binding var selection: Destination; let onReselect: (Destination) -> Void }`. Reselecting pops that tab's path to root, which preserves today's behavior.

- [ ] **Step 1:** Add `PillTabBar` with three 44-plus-high buttons (icon above label), `Palette.tabBarSelected` capsule behind the selected one, a `Palette.tabBarBackground` capsule with a `tabBarEdge` stroke and shadow, and `.accessibilityAddTraits(.isSelected)` on the selected tab.
- [ ] **Step 2:** In `MainTabView`, hide the system bar with `.toolbar(.hidden, for: .tabBar)` on each stack, overlay `PillTabBar` at the bottom above the safe area, and add `.safeAreaInset(edge: .bottom) { Color.clear.frame(height: Metrics.tabBarHeight + Metrics.tabBarOffset) }` so content clears it.
- [ ] **Step 3:** Run in the simulator in both appearances. Check that each tab selects, reselecting pops to root, VoiceOver reads "Home, selected, tab", and the last Home row scrolls above the pill.
- [ ] **Step 4:** `git commit -m "feat: floating pill tab bar on iOS"`

### Task 12: Home hero and item detail header on iOS

**Files:**
- Create: `ios/MediaTrack/DesignSystem/Components/HeroBackdrop.swift`
- Modify: `ios/MediaTrack/Features/Home/HomeView.swift`, `HomeModel.swift`, `ios/MediaTrack/Features/ItemDetail/ItemDetailView.swift`
- Test: `ios/MediaTrackTests/ViewModelTests.swift`

**Interfaces:**
- Produces: `HomeModel.hero: LibraryEntry?` (first in progress) and `HomeModel.otherInProgress: [LibraryEntry]`. `MediaType.heroEyebrow: String` ("CONTINUE WATCHING", "CONTINUE READING" or "CONTINUE PLAYING", same mapping as Task 5).

- [ ] **Step 1: Write the failing tests:** `testHeroIsFirstInProgress`, `testNoHeroWhenEmpty`, and `testHeroEyebrowPerType` (all four types), mirroring Task 5's assertions.
- [ ] **Step 2:** Run them. Expected: FAIL.
- [ ] **Step 3:** Implement the model members. For `HeroBackdrop(url:)`, use `AsyncImage` with `.blur(radius: 30)`, a bottom gradient to `Palette.background`, a 40% black top scrim, `.ignoresSafeArea(edges: .top)`, and `accessibilityHidden(true)`. On Home, show the hero (eyebrow, title with `lineLimit(3)`, meta, and an "Open" `NavigationLink` with `accessibilityLabel("Open \(title)")`), then the other in-progress covers and recent rows with thumbnails. On item detail, use the same backdrop with the cover, eyebrow, title and creator, then a row of the status menu and "Add log".
- [ ] **Step 4:** Run the tests. Expected: PASS. Then do a simulator check in both appearances, with and without a cover, and with a long title.
- [ ] **Step 5:** `git commit -m "feat: Cinema heroes on iOS Home and item detail"`
