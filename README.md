# MediaTrack

Track and review the movies, TV shows, books and games you consume, in one cross-platform app (Windows, macOS, Linux) built with Avalonia and ASP.NET Core, plus native SwiftUI iOS and macOS clients in `apple/`.

## Status

Early development (0.5.1). See [docs/design.md](docs/design.md) for the design and [TODO.md](TODO.md) for the roadmap.

## Getting started

See [docs/setup.md](docs/setup.md).

## Layout

- `src/MediaTrack.Api`: ASP.NET Core Minimal API, EF Core + Postgres, Identity
- `src/MediaTrack.Contracts`: request/response types shared by API and client
- `src/MediaTrack.Client`: shared Avalonia UI (MVVM with CommunityToolkit.Mvvm)
- `src/MediaTrack.Client.Desktop`: platform head
- `web/`: website (SvelteKit, TypeScript, Bun)
- `apple/`: native SwiftUI iOS and macOS apps (scaffold; see [docs/apple.md](docs/apple.md))
- `tests/`: xUnit tests

## Attribution

This application uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB.

## License

[MIT](LICENSE)
