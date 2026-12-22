# Development setup

## Required

1. .NET SDK 10 (pinned in `global.json`).
2. [OrbStack](https://orbstack.dev) (or any Docker engine). Check with `docker info`.
3. Restore local tools (CSharpier, EF Core CLI):

   ```bash
   dotnet tool restore
   ```

4. A TMDB API Read Access Token from <https://www.themoviedb.org/settings/api>. Store it as a user secret for the API (never commit it):

   ```bash
   dotnet user-secrets set "Tmdb:ReadAccessToken" "<token>" --project src/MediaTrack.Api
   ```

5. A Google Books API key: in [Google Cloud Console](https://console.cloud.google.com/apis/library/books.googleapis.com), enable the Books API, then create an API key under **Credentials** (restrict it to the Books API). Store it the same way:

   ```bash
   dotnet user-secrets set "GoogleBooks:ApiKey" "<key>" --project src/MediaTrack.Api
   ```

6. An IGDB (Twitch) app for games: turn on two-factor authentication for your Twitch account, then register an application in the [Twitch Developer Console](https://dev.twitch.tv/console/apps) with OAuth Redirect URL `http://localhost` and Client Type **Confidential**, and generate a client secret. The API exchanges these for an access token itself ([IGDB docs](https://api-docs.igdb.com/#account-creation)):

   ```bash
   dotnet user-secrets set "Igdb:ClientId" "<client id>" --project src/MediaTrack.Api
   ```

   ```bash
   dotnet user-secrets set "Igdb:ClientSecret" "<client secret>" --project src/MediaTrack.Api
   ```

## Run locally

Start Postgres and the API (built from the `Dockerfile`, reading the user secrets above) on `http://localhost:5180`:

```bash
docker compose up -d --build
```

To run the API from your IDE or with `dotnet run` instead, start only the database:

```bash
docker compose up -d db
```

```bash
dotnet run --project src/MediaTrack.Api
```

```bash
dotnet run --project src/MediaTrack.Client.Desktop
```

On first launch, enter your email and a password and choose **Create account**. The API accepts only this first account; after that, use **Log in**.

To keep the library in a hosted database instead, see [supabase.md](supabase.md).

Daily builds use the desktop-only solution filter, so mobile tooling is optional:

```bash
dotnet build MediaTrack.Desktop.slnf
```

## Website

The website in `web/` runs against the local API above. It needs [Bun](https://bun.sh) 1.2 or newer.

1. Install the packages, in `web/`:

   ```bash
   bun install
   ```

2. Start it on <http://localhost:5173>. It forwards `/api` and `/health` to `http://localhost:5180`:

   ```bash
   bun run dev
   ```

To open it on a phone on the same Wi-Fi, start it with `bun run dev --host` and use the network address it prints.

Checks, also run by CI: `bun run check`, `bunx oxlint --deny-warnings`, `bunx oxfmt --check`, `bun run test` and `bun run build`.

## Optional: mobile

### Native SwiftUI apps

1. Open `apple/MediaTrack.xcodeproj` in Xcode 16 or newer.
2. Pick the `MediaTrack` scheme and an iOS 17 simulator, or `MediaTrackMac` and "My Mac", then run.
3. The login screen defaults to `http://localhost:5180/`; on a device, use the Mac's LAN address.

See [apple.md](apple.md) for the apps' scope, tests and layout.

### Real phone on Wi-Fi

The API listens on all interfaces in Development. On the phone's login screen, set the API URL to `http://<your-mac-ip>:5180`.

## Archive

Kept for reference only. The Android head (`src/MediaTrack.Client.Android`) no longer exists and is not built anywhere.

### Android (discontinued)

1. Install the workload: `dotnet workload install android`.
2. Install the Android SDK and a JDK, either through Android Studio or with `dotnet build src/MediaTrack.Client.Android -t:InstallAndroidDependencies -p:AcceptAndroidSDKLicenses=True`.
3. Build: `dotnet build src/MediaTrack.Client.Android`.
