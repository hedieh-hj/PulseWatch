# PulseWatch

PulseWatch is an open-source HTTP/HTTPS monitoring dashboard for endpoint availability, response time, status transitions and incidents.

> Bootstrap status: this repository targets the installed .NET 7 SDK so it builds in this environment. Upgrade `TargetFramework` to the latest supported LTS when that SDK is available.

## Architecture

PulseWatch uses a modular-monolith shape. Domain rules are isolated from the HTTP host and worker, so PostgreSQL, SignalR and notification adapters can be added without moving business logic into controllers.

```text
Api ───────┐
Worker ────┼──> Application ──> Domain
           └──> Infrastructure
Web (Vue) ─────── REST API / SignalR boundary
```

The Worker uses a central loop and each monitor's `NextCheckAtUtc`; it does not create one permanent timer per monitor. The production persistence adapter should acquire a lease before executing a check, making the flow safe for multiple worker instances.

## Current vertical slice

- Monitor model with allowed intervals, failure/recovery thresholds and status transitions.
- SSRF guard for schemes, loopback, private/reserved IP literals and ports.
- Central Worker using `IHttpClientFactory`, cancellation and per-monitor timeout.
- Monitor list/create/pause/resume/check history/uptime endpoints.
- Incident list and acknowledge endpoint.
- Health endpoint at `/api/health`.
- Vue/Vite responsive dashboard shell.
- Docker Compose topology for PostgreSQL, API, Worker and frontend.
- EF Core/Npgsql persistence adapter activated with `PULSEWATCH_USE_DATABASE=true`; local development keeps an in-memory fallback.
- JWT Register/Login/Refresh endpoints with ownership derived from the authenticated user claim.
- Daily batch retention worker for old check results (90 days by default).

## Run locally

```powershell
$env:DOTNET_CLI_HOME = "$PWD/.dotnet-cli"
dotnet restore PulseWatch.sln --ignore-failed-sources
dotnet build PulseWatch.sln --no-restore
dotnet run --project src/PulseWatch.Api/PulseWatch.Api.csproj
```

Run domain checks with `dotnet run --project tests/PulseWatch.UnitTests/PulseWatch.UnitTests.csproj`.

The frontend is in `src/PulseWatch.Web`. Install Node.js 20+ and run `npm install; npm run dev` from that directory.

## Docker

Copy `.env.example` to `.env`, change secrets, then run `docker compose up --build`.

Real secrets must stay in environment variables or a secret manager and must never be committed.

Authentication endpoints are `POST /api/auth/register`, `POST /api/auth/login` and `POST /api/auth/refresh`. Send the returned access token as `Authorization: Bearer <token>`.

## Security and uptime

User URLs are an SSRF boundary. Production must validate every DNS result, revalidate redirects, enforce response-size limits, redact sensitive headers, and use an allowlist for private-network monitoring. Private-network monitoring defaults to false.

Uptime is `successful completed checks / total completed checks * 100`; pending and skipped checks are excluded. This MVP method can overrepresent long outages when checks are sparse, so time-weighted daily aggregates are planned.

## MVP status

Implemented: HTTP checks with failure/recovery thresholds, incidents, JWT auth, ownership from claims, EF Core/Npgsql adapter, SignalR updates, webhook channel API, SSL endpoint, public status pages, rate limiting, security headers, CORS, correlation IDs, retention worker and responsive Vue dashboard shell.

Still planned for production hardening: persistent Identity/refresh-token storage in PostgreSQL, encrypted monitor headers, DNS rebinding-safe resolution and redirect revalidation, email delivery, OpenTelemetry exporters, Testcontainers integration suite, and the remaining CRUD screens.

## Roadmap

Production Identity persistence, encrypted secrets, DNS rebinding-safe SSRF resolution, email delivery, OpenTelemetry exporters, Testcontainers integration suite, and remaining CRUD screens.

## License

MIT. See [LICENSE](LICENSE).
