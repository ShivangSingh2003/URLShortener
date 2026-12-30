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
git clone https://github.com/ShivangSingh2003/URLShortener.git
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

[k6](https://k6.io) scripts and reports are in `load-tests/`. They measure the redirect endpoint, which reads the link and writes one analytics row per request.

Conditions: Release build; k6, the API and PostgreSQL on the same Windows machine; 1 minute per run. The numbers are useful for comparing changes, not as production capacity.

| Virtual users | Requests/sec (pool 100 → 80) | p95 latency (pool 100 → 80) | Failed requests (pool 100 → 80) |
| --- | --- | --- | --- |
| 10 | 5,069 → 5,054 | 3.3 ms → 3.1 ms | 0 → 0 |
| 50 | 5,827 → 5,882 | 13.4 ms → 13.3 ms | 0 → 0 |
| 100 | 1,343 → 5,920 | 136 ms → 26 ms | 35 → 0 |
| 200 | 1,265 → 6,477 | 1.14 s → 43 ms | 39 → 0 |

**Finding:** Npgsql's default pool (100) matched PostgreSQL's connection limit, while other clients such as pgAdmin also held connections. Under 100+ users, PostgreSQL refused connections (`53300: too many clients already`) and throughput collapsed. Capping the pool at 80 makes extra requests wait for a free connection instead. With several API instances, their pools combined must stay under the limit.

To run, with the API started using `dotnet run -c Release --project URLShortener.Api --launch-profile https`, go to the folder containing `redirect.js`:

```bash
k6 run -e SHORT_CODE=<yourCode> -e VUS=50 redirect.js
```

## Planned

- Deployment
- Redis caching for redirects
- Queue-based click recording
- Multiple instances behind a load balancer
- Rate limiting
