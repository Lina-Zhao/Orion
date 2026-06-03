# CLAUDE.md — Orion

Full-stack monorepo: Next.js 16 + ASP.NET Core 10 + Microsoft Entra auth + Azure SQL.
For setup/deploy details see `README.md`, `DEPLOYMENT.md`, `BEST_PRACTICES.md` — don't duplicate them here.

## Layout

- `server/` — ASP.NET Core 10 Web API (`Microsoft.NET.Sdk.Web`, net10.0), EF Core, JWT bearer auth.
- `server.Tests/` — xUnit tests, EF Core **InMemory** provider (no Azure/Entra needed).
- `web/` — Next.js 16 + React 19 SPA, MSAL auth, Vitest tests.
- `Orion.sln` — references `server` and `server.Tests`.

## Domain model

- `AppUser` — has `Role: UserRole` (`ItemsRead=0` | `ItemsReadWrite=1`); unique `Oid` (Entra object id). Auto-created on first login from token claims in `UserContextService`.
- `Item` — title/content + `CreatedByUser` / `UpdatedByUser` navigation. `AppUser` has **no** Items collection (FK mapped via plain `.WithMany()`).
- `AuditLog` — written on **every** mutation (Create/Update/Delete) by `ItemsController`.

## RBAC

- Read (`GET`) — any authenticated user.
- Write (`POST`/`PUT`/`DELETE`) — `ItemsReadWrite` only; enforced in `ItemsController`.
- Web gates write UI through `canWrite(role)` in `web/lib/rbac.ts` — use this helper, never compare the role string inline.

## Commands

| Task | Command |
|------|---------|
| Build server | `dotnet build server/server.csproj` |
| Test server | `dotnet test server.Tests/server.Tests.csproj` |
| Run server | `cd server && dotnet run` (needs Azure SQL + Entra) |
| Test web | `cd web && pnpm test` |
| Lint web | `cd web && pnpm lint` |
| Build web | `cd web && pnpm build` |
| Dev web | `cd web && pnpm dev` |

## Hard rules

- **Any new Item mutation must write an `AuditLog`** — match the existing pattern in `ItemsController`.
- **Tests use EF Core InMemory, never a real DB** — no test may require Azure/Entra credentials.
- Schema changes go through EF migrations (`dotnet ef migrations add`), never hand-edited SQL.
- The web write-permission check is `canWrite()` only.

## Standard task loop (harness)

1. **Plan** (plan mode for non-trivial work).
2. **Implement** — delegate to `backend-dev` / `frontend-dev` subagents when the task is clearly one side.
3. **Constrain** — project hooks auto-run format/build/lint on edits.
4. **Verify** — `dotnet test` + `pnpm test` locally; CI (`.github/workflows/ci.yml`) re-runs both on every PR as the gate. For any auth/token/SQL change, do an explicit security pass (review the token-injection and SQL paths) before merge.
5. **Reflect** — `/learn` at the end to archive a reflection to the Lyra repo.
