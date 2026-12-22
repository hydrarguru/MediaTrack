# Supabase as the hosted database

**Why:** keep the library somewhere other than one Mac, and prepare for hosting the API later.

**Goals**

- The API can use a Supabase Postgres database through configuration alone.
- Local Postgres stays the default for development and tests.
- The existing library, including the account, can be copied across.

**Non-goals:** Supabase Auth, Storage, Realtime or client SDKs; hosting the API; offline sync.

**Constraints**

- The Data API is turned off. EF Core creates tables in `public`, including the account table, and Supabase can expose that schema ([source](https://supabase.com/docs/guides/api/securing-your-api)).
- Connections use the session pooler on port 5432: it works on IPv4-only networks and supports session state ([source](https://supabase.com/docs/guides/database/connecting-to-postgres)).
- Connections use `VerifyFull`, because Npgsql's default does not validate certificates ([source](https://www.npgsql.org/doc/security.html)).
- Local Postgres is version 18 and Supabase documents version 17, so the API creates the schema and only data is copied.
- The repo is public: connection strings live in user secrets or the git-ignored `.env`.

## Approaches

1. **Hosted database only (chosen):** one configurable value, with no client changes or new packages.
2. **Database and Supabase Auth:** replaces Identity in the API and both client codebases, with little gain for one user.
3. **Clients talk to Supabase directly:** drops the API, but validation and catalog keys live there.

## Design

- `compose.yaml` reads `MEDIATRACK_DB` and falls back to the local database. `dotnet run` reads `ConnectionStrings:Default` from user secrets.
- `docs/supabase.md` covers setup, copying the library, backups and switching back.
