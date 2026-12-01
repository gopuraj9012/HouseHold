# HouseHold

A marketplace that connects people who need household services (home repairs, cleaning, delivery, landscaping, furniture assembly) with local providers.

## Stack

| Part | Tech |
| --- | --- |
| Web app | Angular 21, Angular Material (`household.client`) |
| API | ASP.NET Core 10, Identity + JWT (`HouseHold.Server`) |
| Layers | `HouseHold.Domain`, `HouseHold.Application`, `HouseHold.Infrastructure` |
| Database | SQL Server, EF Core 10 migrations |
| Payments | Razorpay for India, Stripe elsewhere (coming in step 4) |

## Run it

### Visual Studio

1. Open `HouseHold.slnx`.
2. The development database is SQL Server LocalDB (`(localdb)\MSSQLLocalDB`), set in `HouseHold.Server/appsettings.Development.json`. To use another instance, override `ConnectionStrings:Default` with user secrets.
3. Start `HouseHold.Server` (https profile). It applies migrations on start and launches the Angular app through the SPA proxy at https://localhost:62475.

### Command line

```bash
dotnet tool restore
dotnet run --project HouseHold.Server --launch-profile https
# in another terminal
cd household.client && npm install && npm start
```

### Docker

```bash
docker compose up --build
```

Then open http://localhost:8080. SQL Server is exposed on `localhost,14333` (user `sa`, password `Dev_Passw0rd!` unless you set `SQL_SA_PASSWORD`).

## Demo accounts (Development)

When `Seed:DemoAccounts` is on (it is in `appsettings.Development.json`), the API creates these on start. Password for all: `Demo@12345`.

| Email | Role |
| --- | --- |
| `client@household.local` | Client |
| `provider@household.local` | Provider, approved, all categories, based in Bengaluru |
| `admin@household.local` | Admin (approves providers) |

Free providers can send 10 quotes a month (`Marketplace:FreeQuotesPerMonth`).

## Tests

```bash
dotnet test HouseHold.Backend.slnf
cd household.client && npx ng test --watch=false
```

## API so far

| Method | Path | What it does |
| --- | --- | --- |
| POST | `/api/auth/register` | Sign up as `Client` or `Provider` |
| POST | `/api/auth/login` | Returns a JWT |
| GET | `/api/auth/me` | Current user (needs a token) |
| GET | `/api/categories` | Active service categories |
| GET | `/api/providers?categoryId&lat&lng&radiusKm` | Approved providers, nearest and best rated first |
| GET/PUT | `/api/providers/me` | Provider's own profile: services, radius, location |
| GET | `/api/providers/{id}` · `/reviews` | Public profile and reviews |
| POST | `/api/jobs` | Client posts a job |
| GET | `/api/jobs/mine` · `/api/jobs/{id}` | Client's jobs, job detail |
| GET | `/api/jobs/{id}/quotes` | Quotes on a job (client) |
| POST | `/api/jobs/quotes/{id}/accept` · `/api/jobs/{id}/cancel` · `/api/jobs/{id}/review` | Book, cancel, review |
| GET | `/api/jobs/open` · `/api/jobs/assigned` · `/api/jobs/quotes/mine` | Provider's job feed, booked jobs, quotes |
| POST | `/api/jobs/{id}/quotes` · `/api/jobs/quotes/{id}/withdraw` · `/api/jobs/{id}/complete` | Quote, withdraw, complete |
| GET/POST | `/api/conversations` · `/{id}/messages` · `/{id}/read` | Chat per job |
| WS | `/hubs/chat` | Live `message` and `jobUpdated` events (SignalR) |
| GET/POST | `/api/admin/providers/pending` · `/{id}/approve` · `/{id}/reject` | Provider approval (admin) |
| GET | `/health` | Health check |
| GET | `/openapi/v1.json` | OpenAPI document (Development only) |

## Migrations

```bash
dotnet ef migrations add <Name> -p HouseHold.Infrastructure -s HouseHold.Server -o Persistence/Migrations
dotnet ef database update -p HouseHold.Infrastructure -s HouseHold.Server
```
