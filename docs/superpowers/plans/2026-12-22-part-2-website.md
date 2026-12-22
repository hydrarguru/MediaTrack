# Part 2: Svelte Website Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Svelte website in `web/` that does everything the Avalonia app does today, run locally against the existing API.

**Architecture:** A SvelteKit single-page app with no server code. All API access goes through `src/lib/api.ts`, all rules without a screen live in small tested modules in `src/lib/`, and each route is one screen that loads its own data. Vite forwards `/api` and `/health` to the local API, as Netlify will later.

**Tech Stack:** Svelte 5, SvelteKit 3, TypeScript 6, Vite 8, Bun, Vitest with Testing Library, markdown-it, Inter, oxlint, oxfmt.

**Spec:** `docs/superpowers/specs/2026-12-22-svelte-web-desktop-design.md`. Look: `2026-12-01-cinema-design-system-design.md` and the layout, sheet and accessibility rules in `2026-12-01-ios-design-system-design.md`.

## Global Constraints

- No API code changes. Hosting is part 3, the desktop app is part 4, and removing Avalonia is part 5.
- No request leaves the site's own address except cover images and images linked in the user's own reviews. The login cookie is never read by scripts.
- WCAG 2.2 AA in light and dark, at 200% zoom and 320 px width. Click targets are 44 px, except half-star targets (24 × 44 px).
- Native `<dialog>`, `<select>`, `<input type="date">`, radio buttons and checkboxes, not custom controls.
- Colors only through the variables in `theme.css`. Don't use `light-dark()`: macOS 14's first webview lacks it.
- SvelteKit 3 names: import with `#lib/file.ts`, `page` from `$app/state`, `resolve` from `$app/paths`. Configuration lives in `vite.config.ts`.
- Dates stay `yyyy-mm-dd` strings. Never pass one through `new Date(string)`, which shifts the day in some time zones.
- User-visible text is copied from the Avalonia app unless this plan gives other text.
- Comments explain why, never what. No inline TODOs.
- The repository is public: no passwords or personal data in tests, screenshots or fixtures.
- Local checks never use the real library or a hosted database. Start Compose only with `env -u MEDIATRACK_DB docker compose --env-file /dev/null -p mediatrack-web-test`, which ignores a hosted address in `.env`. Never touch the volumes `mediatrack_db-data` and `mediatrack_api-keys`.

Every task ends with this, run in `web/`:

```bash
bunx oxlint --fix && bunx oxfmt && bunx oxlint --deny-warnings --format=agent && bun run check && bun run test
```

## Review Focus

1. **The session ends while a long review is open:** the text survives. After login the editor reopens with it (Task 8).
2. **Switching season, media type or search quickly on a slow connection:** a late answer never replaces the newer choice (Tasks 5, 6, 9).
3. **The site is up but the API is down, or a proxy answers with an HTML page and status 200:** a clear error and "API unavailable", never "Connected" or a blank page (Tasks 3, 4).
4. **Saving a log twice, or again after a lost reply:** one log, not two (Task 8).
5. **A crafted `/login?next=` link:** login never sends you to another site (Task 3).

## File Structure

```text
web/
  vite.config.ts  package.json  .oxlintrc.json  .oxfmtrc.json
  static/                       icon.png, tmdb-logo.png, powered-by-google.png
  src/app.html
  src/test/setup.ts             test environment
  src/test/fakeApi.ts           fake fetch and sample data
  src/lib/theme.css             color and size variables
  src/lib/app.css               base styles, buttons, fields, banners
  src/lib/types.ts              API types
  src/lib/criteria.ts           criteria per media type
  src/lib/media.ts              addresses, names and labels per media type
  src/lib/format.ts             dates, stars, card text
  src/lib/uuid.ts  markdown.ts  api.ts  session.ts
  src/lib/components/           Icon, Cover, Sheet, ErrorBanner, StarRating,
                                ConnectionStatus, AccountMenu, AboutDialog,
                                LogEditor, LogRow, Seasons, EpisodeEditor
  src/routes/+layout.ts         ssr = false
  src/routes/+layout.svelte     styles only
  src/routes/+error.svelte      page not found
  src/routes/login/+page.svelte
  src/routes/(app)/+layout.svelte          sidebar and tab bar
  src/routes/(app)/+page.svelte            Home
  src/routes/(app)/search/+page.svelte
  src/routes/(app)/library/[type]/+layout.ts     rejects unknown types
  src/routes/(app)/library/[type]/+page.svelte
  src/routes/(app)/library/[type]/[id]/+page.svelte
```

Tests sit beside the code as `name.test.ts`. Route tests are named `page.test.ts` or `layout.test.ts`, because SvelteKit reserves the `+` prefix.

---

### Task 1: Project, theme and CI

**Files:**
- Create: `web/` project files, `web/src/lib/theme.css`, `web/src/lib/app.css`, `web/src/test/setup.ts`, `web/static/*`
- Test: `web/src/lib/theme.test.ts`
- Modify: `.github/workflows/ci.yml`, `.csharpierignore`, `.editorconfig`

**Interfaces:**
- Produces: scripts `dev`, `build`, `check`, `test`. CSS variables `--background`, `--grouped-background`, `--cell`, `--label`, `--secondary-label`, `--separator`, `--accent`, `--accent-text`, `--on-accent`, `--destructive`, `--destructive-text`, `--fill`, `--field-border`, `--status-online`, `--card-scrim`, `--card-text`, `--tab-bar`, `--tab-bar-selected`, `--tab-bar-edge`, `--cover-shadow`. Classes `large-title`, `title2`, `title3`, `headline`, `footnote`, `caption`, `eyebrow`, `secondary`, `filled`, `tinted`, `plain`, `destructive`, `icon-button`, `group`, `empty-state`.

- [ ] **Step 1: Create the branch and project**

```bash
git switch -c feat/svelte-website
git add -- docs/superpowers/plans/2026-12-22-part-2-website.md
git commit -m "docs: add website plan"
bunx sv create web --template minimal --types ts --no-add-ons --no-install --no-dir-check
cd web
bun remove @sveltejs/adapter-auto
bun add -d @sveltejs/adapter-static vitest jsdom @testing-library/svelte @testing-library/user-event @testing-library/jest-dom @types/markdown-it @types/node oxlint oxfmt
bun add markdown-it @fontsource-variable/inter
```

Commit `bun.lock`. Delete the generated `README.md`, `.vscode/`, `static/robots.txt`, `src/lib/index.ts` and the bare `#lib` import entry. Add the script `"test": "vitest run"`.

- [ ] **Step 2: Configure**

`vite.config.ts`, checked with these versions on 2026-12-22:

```ts
import adapter from '@sveltejs/adapter-static';
import { sveltekit } from '@sveltejs/kit/vite';
import { svelteTesting } from '@testing-library/svelte/vite';
import { defineConfig } from 'vitest/config';

const api = 'http://localhost:5180';

export default defineConfig({
  plugins: [sveltekit({ adapter: adapter({ fallback: '200.html' }) }), svelteTesting()],
  server: { proxy: { '/api': api, '/health': api } },
  test: { environment: 'jsdom', setupFiles: ['src/test/setup.ts'], include: ['src/**/*.test.ts'] },
});
```

`src/test/setup.ts` imports `@testing-library/jest-dom/vitest` and adds the dialog methods jsdom lacks:

```ts
// jsdom has no modal dialogs.
HTMLDialogElement.prototype.showModal = function () {
  this.open = true;
};
HTMLDialogElement.prototype.close = function () {
  if (!this.open) return;
  this.open = false;
  this.dispatchEvent(new Event('close'));
};
```

`.oxfmtrc.json`: `singleQuote` true, `useTabs` false, `tabWidth` 2, `printWidth` 100. `.editorconfig`: 2 spaces for `web/**`. `.csharpierignore`: add `web/`. `src/routes/+layout.ts`: `export const ssr = false;`.

- [ ] **Step 3: Write the failing contrast test**

`theme.test.ts` reads `theme.css` from disk, collects the variables in `:root` and in the `prefers-color-scheme: dark` block, and computes WCAG ratios. Port the pairs, limits and blending from `tests/MediaTrack.Client.Tests/ContrastTests.cs`:

- `test.each(['light', 'dark'])('text pairs meet AA in %s')`: all 17 pairs with their 4.5 or 3.0 limits
- `'tinted buttons meet AA in %s'`: accent text on `--fill` over both page colors, 4.5
- `'progress cards meet AA over a white cover in %s'`: card text on the scrim over white, 4.5
- `'the tab bar meets AA over any page in %s'`: secondary label on the bar and accent text on the selected tab, over black in light mode and white in dark, 4.5

Run: `bun run test`
Expected: FAIL because `theme.css` doesn't exist

- [ ] **Step 4: Add the theme**

Copy every color from `src/MediaTrack.Client/Themes/Tokens.axaml`. Avalonia writes transparency first (`#B3000000`), CSS writes it last (`#000000b3`). `:root` holds light, the media query holds dark, and `color-scheme: light dark` makes native controls follow.

`app.css` carries the type sizes, radii (12 cells, 8 covers, 16 sheets, pill buttons) and spacing from the Cinema spec, using Inter from `@fontsource-variable/inter`. The focus ring is 2 px `--accent` with 2 px offset on `:focus-visible`. Under `prefers-reduced-motion: reduce`, animations, transitions and smooth scrolling are off.

Run: `bun run test`
Expected: PASS

- [ ] **Step 5: Add images and CI**

Copy `Icon.png`, `tmdb-logo.png` and `powered-by-google.png` from `src/MediaTrack.Client/Assets/` to `web/static/`, lower case. `app.html` uses `icon.png` as favicon, has the title "MediaTrack" and `viewport-fit=cover`.

Add a `web` job to `ci.yml`, with `defaults.run.working-directory: web`: checkout, `oven-sh/setup-bun` pinned to its current major version and Bun 1.2.23, `bun install --frozen-lockfile`, `bun run check`, `bunx oxlint --deny-warnings`, `bunx oxfmt --check`, `bun run test`, `bun run build`.

- [ ] **Step 6: Check and commit**

Run: `bun run build && ls build/200.html`
Expected: the file is listed

```bash
git add -- web .github/workflows/ci.yml .csharpierignore .editorconfig
git commit -m "feat: add Svelte website project with Cinema theme"
```

---

### Task 2: Shared rules

**Files:**
- Create: `types.ts`, `criteria.ts`, `media.ts`, `format.ts`, `uuid.ts`, `markdown.ts` in `web/src/lib/`
- Test: one test file beside each except `types.ts`
- Modify: `tests/MediaTrack.Api.Tests/CriteriaTests.cs`

**Interfaces, all consumed by later tasks:**

```ts
// types.ts: the records in src/MediaTrack.Contracts, camelCase, dates and ids as string
type MediaType = 'Movie' | 'TvShow' | 'Book' | 'Game';
type LibraryStatus = 'Planned' | 'InProgress' | 'Completed' | 'OnHold' | 'Dropped';
type CatalogSource = 'Tmdb' | 'Igdb' | 'GoogleBooks';
// CatalogItem, LibraryEntry, AddToLibrary, LogEntry, SaveLog, SeasonSummary, Episode, MarkEpisode, Home, RecentLog, EpisodeProgress

// criteria.ts
const criteria: Record<MediaType, { key: string; label: string }[]>;

// media.ts
type MediaSlug = 'movies' | 'tv' | 'books' | 'games';
const mediaTypes: { slug: MediaSlug; type: MediaType; name: string; icon: string }[]; // Movies, TV, Books, Games
const statuses: LibraryStatus[];
function typeForSlug(slug: string): MediaType | undefined;
function slugForType(type: MediaType): MediaSlug;
function label(value: MediaType | LibraryStatus): string; // "Tv show", "In progress"

// format.ts
function today(now?: Date): string;             // local yyyy-mm-dd
function longDate(date: string): string;        // "1 Sep 2026"
function shortDate(date: string): string;       // "Sep 1"
function stars(halfStars: number): string;      // 7 -> "3.5", 8 -> "4"
function logDates(log: LogEntry): string;
function logScores(log: LogEntry, type: MediaType): string;
function entryMeta(entry: LibraryEntry): string;
function progressText(entry: LibraryEntry, progress?: EpisodeProgress): string;
function recentMeta(recent: RecentLog): string;

function uuidv7(now?: number): string;          // uuid.ts
function renderMarkdown(source: string): string; // markdown.ts, safe for {@html}
```

- [ ] **Step 1: Write the failing tests**

```ts
test('today is the local date, not UTC', () => {
  expect(today(new Date(2026, 0, 5, 0, 30))).toBe('2026-01-05');
  expect(today(new Date(2026, 0, 5, 23, 30))).toBe('2026-01-05');
});
test('dates read the same in every time zone', () => {
  expect(longDate('2026-09-01')).toBe('1 Sep 2026');
  expect(shortDate('2026-09-01')).toBe('Sep 1');
});
test('markdown never runs HTML or scripts', () => {
  const html = renderMarkdown('<img src=x onerror=alert(1)> [a](javascript:alert(1)) **b**');
  expect(html).not.toContain('<img');
  expect(html).not.toContain('href="javascript:');
  expect(html).toContain('<strong>b</strong>');
});
test('review links open outside the page', () => {
  expect(renderMarkdown('[a](https://example.com)')).toContain('target="_blank" rel="noopener noreferrer"');
});
test('ids are version 7 and sort by time', () => {
  expect(uuidv7()).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
  expect(uuidv7(1000) < uuidv7(2000)).toBe(true);
  expect(uuidv7(1000)).not.toBe(uuidv7(1000));
});
```

Also cover, with these exact results:

- `logDates`: "1 Sep 2026 – 3 Sep 2026", "Finished 3 Sep 2026", "Started 1 Sep 2026", "No dates"
- `logScores`: "Story 4 · Acting 3.5", in criteria order, skipping missing scores
- `entryMeta`: "2023 · In progress", and "In progress" without a year
- `progressText`: "1 episode watched · last S1E1", "12 episodes watched · last S2E3", "No episodes watched yet", and "Updated Sep 1" for other types, using the local day of `updatedAt`
- `recentMeta`: "Movie · ★ 4.0 · Sep 3", leaving out missing parts
- `typeForSlug('nope')` is undefined, and every slug converts to a type and back

Run: `bun run test`
Expected: FAIL, modules not found. Add stubs that return empty values and run again, so each test fails on its assertion.

- [ ] **Step 2: Implement**

- `format.ts` splits the date string and uses a fixed English month list, because browsers disagree on "Sep" and "Sept".
- `uuidv7` fills 16 bytes with `crypto.getRandomValues`, then writes the time and version bits. Not `randomUUID`, which is version 4 and missing on plain `http` addresses such as a phone on Wi-Fi.
- `markdown.ts` uses `new MarkdownIt()` with its defaults, which escape HTML and refuse script links. A `link_open` rule adds the target.

Run: `bun run test`
Expected: PASS

- [ ] **Step 3: Tie the criteria to the API**

Add `[Theory] TheWebsiteListsTheSameCriteria(MediaType type)` to `CriteriaTests`. It finds the repository root by walking up from `AppContext.BaseDirectory` to `MediaTrack.slnx`, reads `web/src/lib/criteria.ts`, takes the block from `{type}: [` to the next `]`, and compares its ordered `key: '…', label: '…'` pairs with `Criteria.For(type)`. Change one key in `criteria.ts` first.

Run: `.superpowers/proof/dotnet-in-docker.sh 'dotnet test tests/MediaTrack.Api.Tests'`
Expected: FAIL for that type. Restore the key and rerun: PASS

- [ ] **Step 4: Check and commit**

```bash
git add -- web tests/MediaTrack.Api.Tests/CriteriaTests.cs
git commit -m "feat: add website types, criteria and formatting rules"
```

---

### Task 3: API client and session

**Files:**
- Create: `web/src/lib/api.ts`, `web/src/lib/session.ts`, `web/src/test/fakeApi.ts`
- Test: `web/src/lib/api.test.ts`, `web/src/lib/session.test.ts`

**Interfaces:**
- Consumes: types from Task 2
- Produces:

```ts
// api.ts
class ApiError extends Error { status?: number }  // status is absent for network failures
const api: {
  register(email: string, password: string): Promise<void>;
  login(email: string, password: string): Promise<void>;   // /api/auth/login?useCookies=true
  logout(): Promise<void>;                                 // POST with body {}
  isHealthy(): Promise<boolean>;                           // 5 second limit, never throws
  home(): Promise<Home>;
  search(type: MediaType, query: string): Promise<CatalogItem[]>;
  library(type: MediaType): Promise<LibraryEntry[]>;
  addEntry(request: AddToLibrary): Promise<LibraryEntry>;
  logs(entryId: string): Promise<LogEntry[]>;
  saveLog(entryId: string, logId: string, log: SaveLog): Promise<void>;
  deleteLog(entryId: string, logId: string): Promise<void>;
  seasons(entryId: string): Promise<SeasonSummary[]>;
  episodes(entryId: string, season: number): Promise<Episode[]>;
  markEpisode(entryId: string, season: number, episode: number, mark: MarkEpisode): Promise<void>;
  unmarkEpisode(entryId: string, season: number, episode: number): Promise<void>;
};
function errorMessage(error: unknown): string; // ApiError message; rethrows anything else

// session.ts
function loginPath(url: URL): string;          // /login?next=<path and query>
function safeNext(next: string | null): string;
type LogDraft = { entryId: string; logId: string; log: SaveLog };
function saveDraft(draft: LogDraft): void;     // sessionStorage
function takeDraft(entryId: string): LogDraft | undefined; // removes it

// test/fakeApi.ts
type Reply = unknown | Response | ((body: unknown) => unknown | Response | Promise<unknown>);
function fakeApi(routes: Record<string, Reply>): { calls: { route: string; body: unknown }[] };
// keys such as 'GET /api/home'; an unlisted route fails the test
// plus sample builders: entry(), logEntry(), catalogItem(), season(), episode(), each taking overrides
```

- [ ] **Step 1: Write the failing tests**

Mock `$app/navigation` with `vi.mock('$app/navigation', () => ({ goto: vi.fn() }))`.

| Case | Expected |
|---|---|
| Validation problem with `errors` | the first message in `errors` |
| Problem with only a title | the title |
| 502 with an HTML body | "The API returned 502." |
| 200 with an HTML body on `home()` | "The API sent a response the app couldn't read." |
| `fetch` rejects | "Can't reach MediaTrack. Check your connection and try again." |
| No answer in 30 seconds | "MediaTrack took too long to answer. Try again." |
| 401 on `home()` | `goto` called with `loginPath(location)`, then an `ApiError` with status 401 |
| 401 on `login()` | "Wrong email or password, or your session has expired.", and no `goto` |
| 403 on `register()` | "Registration is closed." |
| `isHealthy()` with 200 "Healthy" | true |
| `isHealthy()` with 200 HTML, 503, or no answer | false |
| `search('Movie', 'a&b')` | requests `/api/catalog/movies?query=a%26b` |

```ts
test.each([
  ['/library/tv?x=1', '/library/tv?x=1'],
  ['//evil.example', '/'],
  ['/\\evil.example', '/'],
  ['/\t/evil.example', '/'],
  ['https://evil.example', '/'],
  ['/login', '/'],
  [null, '/'],
])('after login, %s goes to %s', (next, expected) => expect(safeNext(next)).toBe(expected));
```

A draft is returned once, only for its own entry, and unreadable stored text counts as no draft.

Run: `bun run test`
Expected: FAIL on assertions, with stubs in place

- [ ] **Step 2: Implement**

One private `request(method, path, body?)` does the fetch, timeout, 401 and error handling for every call. The timeout is 30 seconds because Netlify stops at 26. `safeNext` resolves the value with `new URL(next, location.origin)` and accepts it only when the origin is unchanged.

Run: `bun run test`
Expected: PASS

- [ ] **Step 3: Check and commit**

```bash
git add -- web && git commit -m "feat: add website API client and session handling"
```

---

### Task 4: Login and shell

**Files:**
- Create: `login/+page.svelte`, `(app)/+layout.svelte`, `+error.svelte`, `+layout.svelte`, and components `Icon`, `Sheet`, `ErrorBanner`, `ConnectionStatus`, `AccountMenu`, `AboutDialog`
- Test: `login/page.test.ts`, `(app)/layout.test.ts`, `components/Sheet.test.ts`

**Interfaces:**
- Consumes: `api`, `errorMessage`, `safeNext`, `mediaTypes`
- Produces: `<Icon name size?>` (hidden from screen readers), `<ErrorBanner message={string | null}>` (`role="alert"`), `<Sheet open title onclose>` with children, `<AboutDialog open onclose>`

- [ ] **Step 1: Write the failing tests**

Login:
- `'logs in and returns to the page you came from'`: with `?next=/library/tv`, `goto` gets `/library/tv` and `replace: true`
- `'creates the account, then logs in'`: the calls are register, then login
- `'shows the API message and keeps the email'`: a 401 shows the message in an alert
- `'ignores a second click while logging in'`: one login call

Shell:
- `'marks the current page'`: at `/library/tv/1` the TV link has `aria-current="page"`
- `'shows the connection status'`: "Checking…", then "Connected" or "API unavailable"
- `'checks the connection every 30 seconds and stops when you leave'`: fake timers
- `'logs out'`: calls logout, then goes to `/login`
- `'stays logged in when logout fails'`: shows the error, no `goto`
- `'About shows the version and every attribution'`: version from `package.json`, TMDB notice, Google Books and IGDB text, logos with names "TMDB" and "Powered by Google"

Sheet: opens as a dialog named by its title, and Escape or Cancel calls `onclose` once.

Run: `bun run test`
Expected: FAIL on assertions

- [ ] **Step 2: Implement**

- **Login:** a real `<form>` with labels, `type="email" autocomplete="username"`, `type="password" autocomplete="current-password"`, "Log in" as submit and "Create account" as a plain button that also checks the form's validity.
- **Icon:** the paths from `src/MediaTrack.Client/Themes/Icons.axaml`, drawn as strokes in a 24 × 24 box. No icon package.
- **Shell:** CSS switches layout at 700 px. The sidebar (240 px) holds the wordmark, Home, Search, a separator, the four types, connection status and the account menu. Below 700 px, the pill tab bar holds Home, Library (to `/library/movies`) and Search, and a bar at the top of the page holds status and the account menu. Pages get 86 px bottom padding plus `env(safe-area-inset-bottom)`. Hide unused navigation with `display: none`, so screen readers find one.
- **Account menu:** `<details>` with "About MediaTrack" and "Log out". Escape closes it and returns focus.
- **Skip link** to the main content, and a `<title>` per page: "TV · MediaTrack".
- **Version:** `web/package.json` starts at 0.6.0. Vite's `define` passes it in.

Run: `bun run test`
Expected: PASS

- [ ] **Step 3: Try it against the API**

With ports 5180 and 5432 free, run `env -u MEDIATRACK_DB docker compose --env-file /dev/null -p mediatrack-web-test up -d --build` in the repository root and `bun run dev` in `web/`. Create a made-up account, log out, log in and reload.
Expected: the account is created, reload keeps the login, and the login cookie is marked HttpOnly

- [ ] **Step 4: Check and commit**

```bash
git add -- web && git commit -m "feat: add website login, navigation and About"
```

---

### Task 5: Library

**Files:**
- Create: `library/[type]/+layout.ts`, `library/[type]/+page.svelte`, `components/Cover.svelte`
- Test: `library/[type]/page.test.ts`, `components/Cover.test.ts`

**Interfaces:**
- Produces: `<Cover url={string | null} size?>`: decorative (`alt=""`), lazy, 2:3, and a plain `--fill` box when the address is missing or fails

- [ ] **Step 1: Write the failing tests**

- `'lists covers with title and meta, newest first'`: link name "Severance, 2022, In progress", target `/library/tv/<id>`
- `'filters by status'` and `'sorts by title without regard to case'`
- `'shows "No items to show." for an empty list'`
- `'shows the API error'`
- `'ignores a late answer for the previous type'`: movies answer after switching to TV, and only TV shows appear
- `Cover`: an image error leaves the placeholder

Run: `bun run test`
Expected: FAIL on assertions

- [ ] **Step 2: Implement**

`+layout.ts` calls `error(404, 'Page not found')` when `typeForSlug` finds nothing. Loading runs in an `$effect` on the type, and its cleanup marks the request outdated. Filter ("All" plus the statuses) and sort ("Recently updated", "Title") are labeled selects and stay when the type changes. Narrow screens also get links for the four types. The grid uses `repeat(auto-fill, minmax(…, 1fr))` and fits two columns at 320 px.

Run: `bun run test`
Expected: PASS

- [ ] **Step 3: Check and commit**

```bash
git add -- web && git commit -m "feat: add website library"
```

---

### Task 6: Search

**Files:**
- Create: `search/+page.svelte`
- Test: `search/page.test.ts`

- [ ] **Step 1: Write the failing tests**

- `'searches the chosen type with a trimmed query'`; a blank query sends nothing
- `'ignores results from an outdated search'`: the first search answers after the second
- `'clears results when the type changes or the query is emptied'`, including a search still running
- `'adds with the chosen status'`: body holds `source`, `externalId`, `type`, `status` and a version 7 id. "Added" replaces the button and is announced
- `'retries with the same id'`: the first add fails, the second sends the same id. After changing the status, it sends a new one, because the API ignores a repeated id
- `'shows author and Google Books link for books'`: "by Ursula K. Le Guin", and `https://books.google.com/books?id=` plus the encoded id
- `'says when nothing matches'`: "No results. Try another title."

Run: `bun run test`
Expected: FAIL on assertions

- [ ] **Step 2: Implement**

The form has a type radio group (Movies, TV, Books, Games), a `type="search"` field and "Search". "Add as" is a labeled select starting at "Planned". Each button is named "Add <title>". "Searching…" and the result messages share one `role="status"` element. The outside link uses `target="_blank" rel="noopener noreferrer"`.

Run: `bun run test`
Expected: PASS

- [ ] **Step 3: Check and commit**

```bash
git add -- web && git commit -m "feat: add website search"
```

---

### Task 7: Home

**Files:**
- Create: `(app)/+page.svelte`
- Test: `(app)/page.test.ts`

- [ ] **Step 1: Write the failing tests**

- `'leads with the first item in progress'`: title, "CONTINUE WATCHING" (reading for books, playing for games), progress text, and a link named "Open Severance"
- `'lists the other items in progress with episode progress'`: the first item isn't repeated
- `'shows no hero or row when nothing is in progress'`: "Nothing in progress. Set an item's status to In progress to see it here."
- `'shows recent logs'`: meta text, link to the item, and "No log entries yet. Open an item to log it." when empty
- `'never shows a spoiler review'`: "Review hidden: contains spoilers", and the review text is nowhere in the page
- `'shows the API error'`: with no empty-state text beside it

Run: `bun run test`
Expected: FAIL on assertions

- [ ] **Step 2: Implement**

The hero follows the Cinema spec: a blurred cover fading to solid `--background` before the text starts. The row scrolls sideways with 300 × 140 cards and previous and next buttons, and becomes a vertical list below 700 px. The review preview is plain text cut at two lines.

Run: `bun run test`
Expected: PASS

- [ ] **Step 3: Check and commit**

```bash
git add -- web && git commit -m "feat: add website home"
```

---

### Task 8: Item detail and logs

**Files:**
- Create: `library/[type]/[id]/+page.svelte`, `components/StarRating.svelte`, `components/LogEditor.svelte`, `components/LogRow.svelte`
- Test: `library/[type]/[id]/page.test.ts`, `components/StarRating.test.ts`

**Interfaces:**
- Consumes: `saveDraft`, `takeDraft`, `renderMarkdown`, `criteria`, `Sheet`
- Produces: `<StarRating label bind:value={number | null}>` in half stars 1 to 10, `<LogEditor entry draft onsaved onclose>`, `<LogRow log type onedit ondelete>`

- [ ] **Step 1: Write the failing tests**

Page:
- `'shows "Item not found" with a link to the library'` for an unknown id
- `'saves a new status at once'`: `POST /api/library` with a new id and the item's source, external id and type. This is how the API changes a status; it has no update call
- `'puts the status back when saving fails'`
- `'saves quick status changes in order'`: the second request waits for the first
- `'lists logs'`, and "No logs yet. Add one when you start or finish."
- `'hides a spoiler review until asked'`: the text isn't in the page until "Show review (contains spoilers)" is chosen
- `'asks before deleting a log'`: "Delete this log?", "Its scores and review are deleted too.". Cancel sends nothing, Delete removes it

Editor:
- `'sends scores as half stars and leaves out empty ones'`: 3.5 stars for Story sends `{ story: 7 }`
- `'sends empty dates and a blank review as null'`
- `'opens an existing log with its values and saves to the same id'`
- `'a retry reuses the id'` and `'a second click while saving sends nothing'`
- `'keeps the editor open with the API message'`: "The finish date can't be before the start date."
- `'keeps the text when the session ends'`: a 401 stores a draft. Rendering the page again opens the editor with the same id and text

StarRating: arrow keys move by half a star, choosing "3.5 stars" gives 7, Clear gives null, and the group is named by its criterion.

Run: `bun run test`
Expected: FAIL on assertions

- [ ] **Step 2: Implement**

- The page loads `api.library(type)`, finds the entry, then loads its logs. A failed library call shows the error, not "Item not found".
- **StarRating:** a `<fieldset>` with ten visually hidden radio buttons, each under half of a 48 px star, so the browser supplies keyboard and screen reader behavior. "Clear <label> score" sits beside it.
- **LogEditor:** creates the id when it opens, so every retry reuses it. Native date inputs, the type's criteria, a review field with `maxlength="20000"`, a "Contains spoilers" checkbox, Cancel and Save. Clicking outside doesn't close it, so a stray click can't lose text.
- **LogRow:** visible "Edit" and "Delete" buttons replace the swipe and "more" menu, named with the log's dates.
- The header follows the Cinema spec: blurred backdrop, 80 px cover, eyebrow such as "MOVIE · 2023", title and creator.

Run: `bun run test`
Expected: PASS

- [ ] **Step 3: Check and commit**

```bash
git add -- web && git commit -m "feat: add website item detail and logs"
```

---

### Task 9: TV seasons and episodes

**Files:**
- Create: `components/Seasons.svelte`, `components/EpisodeEditor.svelte`
- Test: `components/Seasons.test.ts`
- Modify: `library/[type]/[id]/+page.svelte`

**Interfaces:**
- Produces: `<Seasons entryId>`, shown only for TV shows

- [ ] **Step 1: Write the failing tests**

- `'lists seasons with watched counts'`: "Season 1 · 3/9 watched"
- `'marks an episode watched today'`: sends the local date and any existing note, and the count goes up
- `'unmarks an episode'`: the count goes down
- `'puts the switch back when saving fails'`: count unchanged, error shown
- `'ignores episodes of a season you left'`
- `'marks the rest of the season and stops at the first failure'`: already watched episodes aren't sent again, and the count matches what was saved
- `'saves a date and note'`: a blank note is sent as null, and an unwatched episode becomes watched
- `'starts the date at today for an unwatched episode'`
- `'isn't shown for a movie'`, in the page test

Run: `bun run test`
Expected: FAIL on assertions

- [ ] **Step 2: Implement**

The season select starts at "Choose a season". Checkboxes are named "Watched 1. Good News About Hell", and each row's button "Edit note and date for 1. Good News About Hell". An episode's checkbox is disabled while it saves. The editor is a `Sheet` with a required "Watched" date and a "Note" field with `maxlength="500"`.

Run: `bun run test`
Expected: PASS

- [ ] **Step 3: Check and commit**

```bash
git add -- web && git commit -m "feat: add website seasons and episodes"
```

---

### Task 10: Full check and documents

**Files:**
- Modify: `docs/setup.md`, `README.md`, `CHANGELOG.md`, `TODO.md`

- [ ] **Step 1: Update the documents**

- `docs/setup.md`: a "Website" section with Bun, `bun install`, `bun run dev`, and `bun run dev --host` for a phone on Wi-Fi.
- `README.md`: `web/` in the layout list. The rewrite waits for part 5.
- `CHANGELOG.md`, Unreleased > Added: "Website (`web/`) with everything the desktop app does, built with Svelte."
- `TODO.md`: remove the web client item. The Avalonia items stay until part 5.

- [ ] **Step 2: Run everything**

In `web/`: `bun install --frozen-lockfile && bunx oxlint --deny-warnings && bunx oxfmt --check && bun run check && bun run test && bun run build`
In the root: `.superpowers/proof/dotnet-in-docker.sh 'dotnet tool restore && dotnet csharpier check . && dotnet test tests/MediaTrack.Api.Tests'`
Expected: all pass

- [ ] **Step 3: Walk through it in the browser**

Against `mediatrack-web-test`, with the catalog keys from the existing user secrets. Do every screen at 320 px, 390 px and desktop width, in light and dark:

1. Add a movie, show, book and game. Change a status, log each with scores and a review, then edit and delete a log.
2. Watch an episode, add a note, mark the season.
3. Repeat add, log and delete with the keyboard only. Focus is always visible and returns after a dialog closes.
4. Zoom to 200%. Nothing is cut off or scrolls sideways except the Home row.
5. Stop the API container. The status turns to "API unavailable" within 35 seconds and each page shows an error.
6. Clear the login cookie with an unsaved review open and save. After login, the review is back.

VoiceOver and a real phone need the user. List them as not checked until then.

- [ ] **Step 4: Remove the test library and commit**

```bash
env -u MEDIATRACK_DB docker compose --env-file /dev/null -p mediatrack-web-test down -v
git add -- docs/setup.md README.md CHANGELOG.md TODO.md
git commit -m "docs: describe the website"
```

After the pull request merges, the user adds the `web` job to the required checks on `main`.

## Decisions to confirm

- **Home shows the hero.** The approved design asks for it, although the current desktop app shows only the row of cards.
- **Unsaved log text survives a lost session** in the browser tab's own storage. The design sends you to the login page but doesn't say what happens to your text.
- **After login you return to the page you were on**, not always Home.
- **Visible Edit and Delete buttons** replace swipe and the "more" menu on logs.
