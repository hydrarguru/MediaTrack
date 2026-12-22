# Supabase database

MediaTrack uses the local Postgres from `compose.yaml` by default. These steps switch the API to a hosted [Supabase](https://supabase.com) database instead. Login, the API and the apps work the same way.

The [free plan](https://supabase.com/pricing) allows 500 MB, pauses a project after a week of inactivity and has no automatic backups.

## Set up the project

1. If you have a library to copy, first run `docker compose up -d --build` once, so its local database is on the current version.
2. Create a project in the Supabase dashboard, in a region close to you, and save the database password.
3. Under **Integrations > Data API**, turn **Enable Data API** off **before connecting the API**. MediaTrack never uses it, and it can expose the tables, including the account and its password hash ([details](https://supabase.com/docs/guides/api/securing-your-api)).
4. Under **Database Settings > SSL Configuration**, download the CA certificate. Save it as `~/.microsoft/usersecrets/supabase-ca.crt`, a folder the API container can already read.
5. Open **Connect** and note the host and user of the **Session pooler** (port 5432). Do not use the transaction pooler (port 6543).

## Connect the API

For Docker, add this line to `.env` in the repo root (git-ignored). Keep the outer single quotes. If the password contains `;`, `=` or quotes, generate a simpler one in the dashboard.

```dotenv
MEDIATRACK_DB='Host=<pooler host>;Port=5432;Database=postgres;Username=postgres.<project ref>;Password=<password>;SSL Mode=VerifyFull;Root Certificate=/home/app/.microsoft/usersecrets/supabase-ca.crt;Maximum Pool Size=10'
```

Start only the API:

```bash
docker compose up -d --build --no-deps api
```

It creates the tables on first start. <http://localhost:5180/health> shows `Healthy` once it is connected.

For `dotnet run`, store the same value as a user secret, with the certificate's full path on your machine:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "<connection string>" --project src/MediaTrack.Api
```

⚠️ The API applies migrations at startup, and `dotnet ef database update` uses the same user secret. Switch back to the local database before working on a branch that changes the schema.

## Copy an existing library

Do this before creating an account on the new database: the copy needs empty tables and brings your account with it.

1. Connect the API once as above so the tables exist, then stop it:

   ```bash
   docker compose stop api
   ```

2. Start the local database and export its data:

   ```bash
   docker compose up -d --wait db
   ```

   ```bash
   docker compose exec db pg_dump -U mediatrack -d mediatrack --data-only --schema=public --exclude-table='"__EFMigrationsHistory"' -f /tmp/library.sql
   ```

3. Copy the certificate into the database container, then import. `psql` asks for the Supabase password. The import is all or nothing, so a failed attempt changes no data.

   ```bash
   docker compose cp ~/.microsoft/usersecrets/supabase-ca.crt db:/tmp/supabase-ca.crt
   ```

   ```bash
   docker compose exec db psql "host=<pooler host> port=5432 dbname=postgres user=postgres.<project ref> sslmode=verify-full sslrootcert=/tmp/supabase-ca.crt" -v ON_ERROR_STOP=1 --single-transaction -f /tmp/library.sql
   ```

4. Start the API again and log in with your existing account:

   ```bash
   docker compose up -d --no-deps api
   ```

The local database is left unchanged.

## Back up

With the local `db` container running and the certificate copied into it as above:

```bash
docker compose exec db pg_dump "host=<pooler host> port=5432 dbname=postgres user=postgres.<project ref> sslmode=verify-full sslrootcert=/tmp/supabase-ca.crt" --data-only --schema=public --exclude-table='"__EFMigrationsHistory"' -f /tmp/backup.sql
```

```bash
docker compose cp db:/tmp/backup.sql ~/mediatrack-backup.sql
```

The file contains your password hash, so keep it private and out of the repo. To restore, start the same MediaTrack version against an empty database, then import the file as in step 3 above.

## Switch back to local

Remove `MEDIATRACK_DB` from `.env` and run `docker compose up -d`. For `dotnet run`:

```bash
dotnet user-secrets remove "ConnectionStrings:Default" --project src/MediaTrack.Api
```

Changes made on Supabase are not copied back.
