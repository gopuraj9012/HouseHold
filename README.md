# HouseHold

A marketplace that connects people who need household services (home repairs, cleaning, delivery, landscaping, furniture assembly) with local providers.

## Stack

| Part | Tech |
| --- | --- |
| Web app | Angular 21, Angular Material (`household.client`) |
| API | ASP.NET Core 10, Identity + JWT (`HouseHold.Server`) |
| Layers | `HouseHold.Domain`, `HouseHold.Application`, `HouseHold.Infrastructure` |
| Database | SQL Server, EF Core 10 migrations |
| Payments | Razorpay for India, Stripe elsewhere |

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
| `admin@household.local` | Admin (full admin panel at `/admin`) |

Free providers can send 10 quotes a month (`Marketplace:FreeQuotesPerMonth`). Premium (₹499 or $9 for 30 days) removes the limit and ranks the provider first.

## Payments

Clients pay for a booked job in the app; the platform keeps `Marketplace:CommissionPercent` (10%). Users in India pay through Razorpay, everyone else through Stripe Checkout. The server always verifies a payment with the gateway (Razorpay signature, Stripe session lookup) before marking it paid, and signed webhooks confirm it too.

Without keys, Development uses a **simulated gateway** (`Payments:AllowSimulated`) so the whole flow works locally. To use real test keys, store them as user secrets, never in a file in the repo:

```bash
cd HouseHold.Server
dotnet user-secrets set "Payments:Razorpay:KeyId" "rzp_test_..."
dotnet user-secrets set "Payments:Razorpay:KeySecret" "..."
dotnet user-secrets set "Payments:Razorpay:WebhookSecret" "..."
dotnet user-secrets set "Payments:Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Payments:Stripe:WebhookSecret" "whsec_..."
```

Webhook URLs: `https://<your-host>/api/payments/webhooks/razorpay` (events `payment.captured`, `order.paid`) and `/api/payments/webhooks/stripe` (event `checkout.session.completed`). Set `App:PublicUrl` in production so Stripe returns users to the right site.

## Tests

```bash
dotnet test HouseHold.Backend.slnf
cd household.client && npx ng test --watch=false
```

## API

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
| POST | `/api/payments/jobs/{jobId}/checkout` | Client starts paying for a booked job |
| GET/POST | `/api/payments/premium` · `/premium/checkout` | Provider's Premium status and purchase |
| POST | `/api/payments/{id}/confirm` | Verify a payment with the gateway after checkout |
| GET | `/api/payments/mine` | Payments made, and income for providers |
| POST | `/api/payments/webhooks/{razorpay\|stripe}` | Signed gateway webhooks |
| POST | `/api/reports` | Report a user, job, review or message |
| GET | `/api/admin/stats` | Admin overview |
| GET/POST | `/api/admin/users` · `/{id}/suspend` · `/{id}/unsuspend` | Users; suspension takes effect immediately |
| GET/POST | `/api/admin/providers?status` · `/{id}/approve` · `/{id}/reject` | Provider approval |
| GET/POST | `/api/admin/jobs?status` · `/{id}/cancel` | Jobs; take down unpaid jobs |
| GET/POST | `/api/admin/reviews?hidden` · `/{id}/hide` · `/{id}/unhide` | Hidden reviews don't count toward ratings |
| GET/POST | `/api/admin/reports?status` · `/{id}/resolve` · `/{id}/dismiss` | Report queue |
| GET/POST/PUT | `/api/admin/categories` · `/{id}` | Add, rename, show or hide categories |
| GET | `/api/admin/payments?status` | All payments |
| GET | `/health` | Health check |
| GET | `/openapi/v1.json` | OpenAPI document (Development only) |

## Migrations

```bash
dotnet ef migrations add <Name> -p HouseHold.Infrastructure -s HouseHold.Server -o Persistence/Migrations
dotnet ef database update -p HouseHold.Infrastructure -s HouseHold.Server
```
