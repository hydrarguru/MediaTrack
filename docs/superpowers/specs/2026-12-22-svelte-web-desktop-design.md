# MediaTrack: Svelte website and Electrobun desktop app

Status: approved 2026-12-22.

Items marked **(call)** were proposed by the author and accepted with the design.

## Intent

MediaTrack has an Avalonia app, two native Apple apps and several design documents, and it feels scattered. This work leaves one interface to maintain: a Svelte website that also runs as the desktop app. The C# API and Postgres stay.

## Goals

- A website, on a subdomain of the user's own site, that does everything the Avalonia app does today.
- A desktop app for macOS, Windows and Linux, built with Electrobun, showing the same interface.
- Good use on a phone browser, because the native iOS app is paused.
- The Avalonia code, its tests and its documentation removed once the replacements work.

## Non-goals

- New tracking features, including those in `TODO.md`.
- Changes to the native Apple apps. `apple/` stays as it is, marked paused.
- Offline use, multiple users, social login.
- A store release, signed installers or automatic updates of the desktop app **(call)**. Interface changes reach it through the website. Unsigned apps can trigger system warnings when opened.

## Anti-goals

- Two versions of the interface that drift apart.
- Two login systems.
- Deleting Avalonia before the website covers what it does.

## Constraints

- The API keeps its current behavior. The logout endpoint is the only code addition.
- The repository is public, so no keys, passwords or connection strings go into git.
- The API runs as a single instance. Migrations at startup (`MigrationExtensions.cs`) and the registration lock (`AuthEndpoints.cs`) depend on that.
- Electrobun officially supports [macOS 14+, Windows 11+ and Ubuntu 24.04+](https://github.com/blackboardsh/electrobun), and [each system needs its own build machine](https://docs.electrobun.dev/electrobun/guides/compatability/).
- Netlify ends proxied requests [after 26 seconds](https://docs.netlify.com/manage/routing/redirects/rewrites-proxies/).
- The Postgres provider must accept encrypted connections from Fly.io (confirmed, see Proof results).
- TMDB, IGDB and Google Books attribution stays visible (`docs/design.md`).

## Approaches

### Interface

1. **One hosted website, with the desktop app as a window onto it (chosen).** One interface and one route to the API. The desktop app needs a connection, as the current one does.
2. **Interface bundled into the desktop app.** Opens without a connection but still can't load the library. Needs a second route to the API and a new desktop release for every interface change.

### Login

1. **Existing ASP.NET Core Identity login with cookies (chosen).** Already in the API and [recommended by Microsoft for browser apps](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization). Needs a logout endpoint.
2. **better-auth on Netlify.** Useful for social login later, but adds a second server component, its own tables, token checks in the API and an account move. No gain for one user with email and password.

## Architecture

```text
mediatrack.<domain>  ->  Netlify: Svelte site
                           /api/*, /health  ->  Fly.io: C# API  ->  provider Postgres
desktop app          ->  opens mediatrack.<domain>
```

```text
src/MediaTrack.Api         C# API, plus logout
src/MediaTrack.Contracts   unchanged
tests/MediaTrack.Api.Tests C# API tests
web/                       Svelte website
desktop/                   Electrobun app
apple/                     paused
```

### API

- Add `POST /api/auth/logout`. It requires a logged-in user and a JSON body (`{}`), clears the login cookie and returns 200, following [Microsoft's sample](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization).
- Bearer login stays, so the paused Apple apps keep working.
- No CORS setup. The site and API share one address.

### Website

- SvelteKit with TypeScript, built as static files with a single-page fallback **(call)**. SvelteKit supplies the routing, and no server code runs on Netlify.
- Bun as the package manager for `web/` and `desktop/` **(call)**.
- Login calls `/api/auth/login?useCookies=true`. The browser holds the cookie and scripts never read it.
- Any 401 outside the login form returns the user to the login page. This also settles the matching TODO item.
- API types and the criteria lists are written by hand in TypeScript **(call)**. The contracts are small, and the endpoints don't describe their response types in OpenAPI. A test in the .NET suite compares the TypeScript criteria keys with `Criteria.cs` so they can't drift unnoticed.
- During development, Vite forwards `/api` and `/health` to `http://localhost:5180`.

| Address | Screen |
|---|---|
| `/login` | Log in, create account |
| `/` | Home |
| `/search` | Search |
| `/library/[type]` | Library: movies, tv, books or games |
| `/library/[type]/[id]` | Item detail |

The type is in the item address because the API has no "get one entry" call. After a reload, the page loads that type's list and finds the entry. An unknown ID shows "Item not found" with a link back to the library.

### Desktop app

- The window loads the website directly, limited to the MediaTrack address and sandboxed with no access to native features.
- If the site can't be reached, the app shows a small local page with a message and a "Try again" button.
- Any blocked link to another `http` or `https` site, such as Google Books, opens in the system browser. Other link types are refused.
- The site address is a build setting. Development builds use the local site.
- The app uses the system webview. The larger bundled Chromium option stays off **(call)**.

### Hosting

- **Fly.io:** the existing `Dockerfile` and one machine that is always on **(call)**, because the daily TMDB refresh runs inside the API. Health check on `/health`.
- **Login keys:** a small Fly volume at `/home/app/.aspnet`, so a redeploy doesn't log everyone out. The non-root container user can write to it (see Proof results).
- **HTTPS:** set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` so the API knows the original request was secure and marks its cookie accordingly.
- **Secrets:** the connection string and catalog keys are set as Fly secrets.
- **Netlify:** builds `web/`, forwards `/api/*` and `/health` to Fly.io, then serves the single-page fallback. The forwarding rules come before the fallback.
- **Subdomain:** a DNS record pointing to Netlify, not a redirect.
- **First account:** copy the existing library before opening the site, which brings the account along. With an empty database, register immediately, because the first account becomes the owner.

The user creates the Netlify, Fly.io and database accounts and enters every password and secret.

## What the website must match

### Look

The [Cinema design](2026-12-01-cinema-design-system-design.md) carries over: colors, type, shapes, heroes, sidebar and floating tab bar, in light and dark. Its color table becomes CSS variables. The layout, sheet and accessibility rules in the [earlier spec](2026-12-01-ios-design-system-design.md) still apply, with one change:

- **Navigation (call):** normal web addresses and browser history replace the separate history kept for each tab. Back, reload and bookmarks work as people expect. Selecting a tab opens its main page.

### Screens

- **Login:** email, password, "Log in" and "Create account". The API address field goes away.
- **Shell:** sidebar from 700 px up, floating tab bar below. Connection status is checked every 30 seconds. The account menu holds About and Log out, and both are also reachable on narrow screens.
- **Home:** hero for the first item in progress, a row of in-progress items with TV episode progress, and recent logs. Spoiler reviews stay hidden.
- **Search:** one media type at a time, a chosen status for added items, "Added" confirmation, book author and Google Books link. Results from an outdated search are ignored.
- **Library:** filter by status, sort by recently updated or title, covers in a grid.
- **Item detail:** status changes save at once. Logs have start and finish dates, half-star scores per criterion, a Markdown review and a spoiler switch. Logs can be added, edited and deleted, with confirmation before deletion.
- **TV:** season picker with watched counts, watched switch per episode, "Mark season watched", and a watched date and note per episode. A failed save puts the switch back.
- **About:** version and catalog attribution.

### Rules that are easy to lose

- New entries and logs use IDs created on the client (UUID v7), and a retry reuses the same ID.
- Scores are sent as whole numbers from 1 to 10, where 1 is half a star. Empty scores are left out.
- "Today" is the user's local date, not UTC.
- Review Markdown never runs embedded HTML or scripts.
- API error messages are shown as they are today, including the first validation message. Network failures and unreadable replies show an error instead of a blank page.

### Accessibility

WCAG 2.2 AA in both color modes: keyboard access to every action, visible focus, named controls, announced errors, and use at 200% zoom and 320 px width. Native elements such as `<dialog>`, `<select>` and date inputs are preferred over custom ones **(call)**. Reduced motion is respected.

## Order of work

Each part gets its own plan and can be merged on its own.

1. **Prove the risky parts.** The logout endpoint, which the cookie test needs, and throwaway tests:
   - An Electrobun window on the user's Mac that keeps a cookie after a restart and opens outside links in the system browser.
   - Login and logout cookies passing through Netlify to the API.
   - A connection from Fly.io to the provider's Postgres.
2. **Website:** the screens, run locally.
3. **Hosting:** Fly.io, Netlify, subdomain and library copy.
4. **Desktop app:** the window and builds for the three systems.
5. **Cleanup:** remove Avalonia and update the documentation.

If the Electrobun test fails, stop and revisit the desktop choice with the user. The website goes ahead either way.

## Cleanup

- Delete `src/MediaTrack.Client`, `src/MediaTrack.Client.Desktop`, `tests/MediaTrack.Client.Tests` and `MediaTrack.Desktop.slnf`. Copy the icon and attribution logos to `web/` first.
- Remove their entries from `MediaTrack.slnx` and `Directory.Packages.props`. CI builds and tests `MediaTrack.slnx` instead.
- Replace `docs/supabase.md` with `docs/hosting.md`, covering any hosted Postgres, Fly.io, Netlify, copying a library, and backups.
- Rewrite the affected parts of `README.md`, `docs/design.md` and `docs/setup.md`. Mark `docs/apple.md` as paused.
- Remove finished and Avalonia-only items from `TODO.md`, and group Apple items under "Paused".
- Record the changes in `CHANGELOG.md`.

## Verification

- **API:** a cookie login reaches a protected endpoint, logout ends that access, and logout without a login returns 401. Existing tests still pass.
- **Website:** unit tests for the rules above, component tests per screen against a fake API, and a contrast test for the color table.
- **CI:** a new `web` job runs type checks, oxlint, the oxfmt check, tests and the build. The user adds it to the required checks on `main`.
- **Manual:** 320 px, 390 px and desktop widths, both color modes, keyboard only, VoiceOver, and a real phone.
- **Desktop:** launch, log in, restart still logged in, outside link, and no connection. macOS is checked on the user's Mac. Windows and Linux need a machine to test on, and until then only their builds are verified.

## Left to the builder

- Markdown library, icon packaging and test tools.
- Component structure and the exact order of screens.
- Fly.io machine size and region, chosen near the database.

## Proof results

Tested 2026-12-22 with Electrobun 2.0.8 on macOS 27 (Apple Silicon) against a local API, and with a temporary Netlify site, Fly.io app and hosted Postgres database.

| Test | Result |
|---|---|
| Login and logout cookies, local | Pass |
| Desktop login after a full restart | Pass |
| Outside links open in the system browser | Pass |
| `file:` link is refused | Pass |
| Login and logout cookies through Netlify | Pass |
| Postgres connection from Fly.io with a verified certificate | Pass |
| Login after an API redeploy, on the hosted site | Pass |
| Desktop window against the hosted site: login after a restart, outside links | Pass |
| Windows and Linux | Not tested |

What changed because of this:

- **Direct window instead of an embedded page.** Electrobun's hosted-app template puts the site in a web view inside a local page. Its content did not appear in the window's accessibility tree on macOS. Loading the site directly in the window exposed every control. VoiceOver itself still needs a check.
- **One rule for outside links.** On macOS, links with and without `target="_blank"` both arrive as a blocked `will-navigate` event, and no popup event fires. Windows and Linux may differ, so check them in part 4.
- **Login session.** A direct window has no option for a named session. The default one kept the login after a restart on macOS. Check this on Windows and Linux too.
- **Fly.io volume.** The login key volume is mounted with the container's own user as owner, so the non-root container can write to it without changes.
- **Database certificate.** The provider's certificate is publicly trusted, so `SSL Mode=VerifyFull` works without a certificate file.

To do in part 3:

- Netlify's free tier adds a "Powered by Netlify" badge to the page. Find out whether it can be turned off.
- Exclude `.build/`, `.superpowers/` and `.env` in `.dockerignore`.
