# Hosting for free

The app is one deployable: the API serves the Angular build from `wwwroot`. It needs **.NET 10**, **one environment variable** (`Jwt__SigningKey`, 32+ random characters) and **a disk that survives restarts** for the SQLite file.

> Free tiers change often. Check each provider's current terms before you commit, and back up the database file.

## Option A: Azure App Service, Free (F1) tier (.NET-native, good for a .NET CV)

1. Build: `./scripts/start.sh` once (fills `backend/NextLevel.Api/wwwroot`), then
   `dotnet publish backend/NextLevel.Api -c Release -o publish`.
2. Create a Linux Web App on the F1 plan with the .NET 10 runtime.
3. App settings:
   - `Jwt__SigningKey` = output of `openssl rand -base64 48`
   - `ConnectionStrings__Default` = `Data Source=/home/data/nextlevel.db` (`/home` is persistent on App Service)
4. Deploy the `publish` folder (VS Code Azure extension, or `az webapp deploy`).
5. F1 limits: the app sleeps when idle (first request is slow) and has a daily CPU quota. Fine for one person.

## Option B: any host that runs a Docker container with a volume

```bash
docker build -t next-level .
docker run -d -p 8080:8080 \
  -e Jwt__SigningKey="$(openssl rand -base64 48)" \
  -v next-level-data:/data \
  next-level
```

Works on an always-free VM (for example Oracle Cloud's Always Free tier) or any provider that offers a persistent volume. The database lives in the `/data` volume.

(The Dockerfile has not been built on the development machine yet: Docker was not installed. Run the build once before relying on it.)

## Swapping SQLite for a hosted database later

The connection string is configuration (`ConnectionStrings__Default`). To move to PostgreSQL: add `Npgsql.EntityFrameworkCore.PostgreSQL`, change `UseSqlite` to `UseNpgsql` in `Program.cs`, regenerate migrations for that provider, and replace the SQLite-specific unique-violation check in `CompletionService.IsUniqueViolation`.

## After deploying

- Put the live link at the top of `README.md`.
- Optionally seed a demo account once: set `Seed__DemoData=true`, start, then remove the setting.
