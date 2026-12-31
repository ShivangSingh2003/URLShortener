# Linkly (backend)

ASP.NET Core Web API for Linkly, a URL shortener. The Angular client lives in [URLShortenerApp](https://github.com/ShivangSingh2003/URLShortenerApp).

## Features

- Short links for anonymous and signed-in users
- Redirects with click tracking (time, referrer, user agent)
- Owner-only analytics: total clicks, clicks per referrer, clicks per day (UTC)
- Email and password accounts with JWT authentication

## Tech stack

.NET 10, ASP.NET Core controllers, Entity Framework Core, PostgreSQL, xUnit, Scalar (API reference).

## Architecture

| Project | Responsibility |
| --- | --- |
| `URLShortener.Api` | Controllers, authentication setup, dependency injection |
| `URLShortener.Application` | Services, DTOs, interfaces, Base62 encoding |
| `URLShortener.Domain` | Entities: `User`, `Url`, `Analytic` |
| `URLShortener.Infrastructure` | EF Core, repositories, ID generator, password hashing, token creation |
| `URLShortener.Tests` | xUnit tests |

## Design decisions

### Short codes

Each link gets a Snowflake-style 64-bit ID, encoded in Base62. IDs are unique without a database round trip or collision retries, provided every running instance has its own `WORKER_ID`.

| Unused | Timestamp (ms since 2026-12-19 UTC) | Worker ID | Sequence |
| --- | --- | --- | --- |
| 1 bit | 41 bits | 4 bits | 8 bits |

This allows 16 workers and 256 IDs per millisecond per worker. When the sequence runs out, the generator waits for the next millisecond. It also waits out backward clock jumps of up to 5 ms and refuses larger ones.

Trade-off: the codes are time-ordered and therefore guessable. Do not treat a short link as a secret.

### Redirects

The redirect currently waits for the click to be saved before responding. This keeps the code simple at the cost of latency.

## Getting started

### Prerequisites

- .NET 10 SDK
- PostgreSQL
- EF Core CLI: `dotnet tool install --global dotnet-ef`

### 1. Clone

```bash
git clone [https://github.com/ShivangSingh2003/URLShortener.git](https://github.com/ShivangSingh2003/URLShortener.git)
cd URLShortener
```

### 2. Configure

Keep secrets out of `appsettings.json`. Use user secrets:

```bash
cd URLShortener.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:postgres" "Host=localhost;Database=urlshortener;Username=postgres;Password=<password>;Maximum Pool Size=80"
dotnet user-secrets set "Jwt:Issuer" "linkly"
dotnet user-secrets set "Jwt:Audience" "linkly-client"
dotnet user-secrets set "Jwt:SecretKey" "<random string of at least 32 characters>"
cd ..
```

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings:postgres` | Database connection |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:SecretKey` | Token signing and validation |
| `Maximum Pool Size` (in the connection string) | Keep below PostgreSQL's `max_connections`. See [Load testing](#load-testing) |
| `ShortUrl:BaseUrl` | Prefix of generated short links. Must be the address this API is served from |
| `WORKER_ID` | 0 to 15, unique per instance. The launch profiles set `0` |

### 3. Create the database

`WORKER_ID` must be set for EF Core commands, because they start the application's host.

```bash
# bash
export WORKER_ID=0
# PowerShell: $env:WORKER_ID="0"

dotnet ef database update --project URLShortener.Infrastructure --startup-project URLShortener.Api
```

### 4. Run

```bash
dotnet run --project URLShortener.Api --launch-profile https
```

This serves `https://localhost:7041`, with the API reference at `/scalar/v1` (Development only).

The default `ShortUrl:BaseUrl` is `https://localhost:44312` (the IIS Express profile). With `dotnet run`, set it to match:

```bash
dotnet user-secrets set "ShortUrl:BaseUrl" "https://localhost:7041" --project URLShortener.Api
```

## API

| Method | Route | Auth | Description |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | None | Body: `emailId`, `password` |
| POST | `/api/auth/login` | None | Returns `token` and `tokenExpiry` (1 hour) |
| POST | `/api/urls` | Optional | Body: `longUrl` (http/https, max 2048 characters) |
| GET | `/{shortCode}` | None | Redirects (302), or 404 |
| GET | `/api/users/me/urls` | Required | Your links, newest first |
| GET | `/api/{shortCode}/analytics` | Required | 404 if the link is not yours |

On `POST /api/urls`, sending no `Authorization` header creates an anonymous link. Sending an invalid or expired token returns 401.

## Tests

```bash
dotnet test
```

## Load testing

[k6](https://k6.io) scripts are in `load-tests/scripts`, and full run notes are in `RESULTS.md`. Benchmarks target the redirect endpoint (`redirect.js`).

Conditions: Release build; k6, the API, and PostgreSQL on the same local machine (29 and 31 December 2026); 60s per VU level. Treat these figures as relative comparisons, not production capacity.

### Redirect throughput (60s per level, 0 failed requests)

| VUs | Inline insert (pool 80) | Queue batch 500 | Queue batch 1000 |
| --- | --- | --- | --- |
| 10 | 5,054 req/s (p95 3.14 ms) | 6,459 req/s (p95 2.95 ms) | 6,984 req/s (p95 2.58 ms) |
| 50 | 5,883 req/s (p95 13.32 ms) | 7,722 req/s (p95 11.88 ms) | 7,612 req/s (p95 12.40 ms) |
| 100 | 5,920 req/s (p95 25.75 ms) | 8,642 req/s (p95 19.41 ms) | 8,037 req/s (p95 21.74 ms) |
| 200 | 6,477 req/s (p95 43.30 ms) | 8,486 req/s (p95 38.06 ms) | 8,205 req/s (p95 41.97 ms) |

### Key findings

- **Connection pool fix:** Before tuning Npgsql (`Maximum Pool Size=80`, `Connection Idle Lifetime=60`), a 100 VU inline-insert run hit 1,225 req/s, p95 161.29 ms, and 29 failures (`53300: sorry, too many clients already`). Capping the pool eliminated failures and kept every click durable.
- **Queue trade-off (10,000-slot in-memory buffer, drop-on-full):** Decoupling writes raised redirect throughput, but a single consumer wrote roughly 5,800–6,600 rows/s. Across the batch 500 full run (~1.88M redirects), 1,310,590 rows were saved (~30% dropped).
- **Batch size 500 vs. 1000:** Full-run `req/s` differed by less than 9% at every VU level (no clear winner from single runs). In separate 100 VU timed runs, batch 1000 reduced unrecorded clicks from 69% to 80% saved (93,676 vs. 145,155 not saved), while increasing batch save time from ~84–86 ms to ~152–162 ms.
- **Next step:** Multiple consumers (or durable spooling/batching) to close the gap between redirect arrival rate and DB write rate without dropping clicks.

To run, with the API started using `dotnet run -c Release --project URLShortener.Api --launch-profile https`, go to `load-tests/scripts`:

```bash
k6 run -e SHORT_CODE=<yourCode> -e VUS=50 redirect.js
```

## Planned

- Deployment
- Redis caching for redirects
- Queue-based click recording
- Multiple instances behind a load balancer
- Rate limiting
