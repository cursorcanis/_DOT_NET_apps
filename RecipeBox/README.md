# RecipeBox: a .NET 11 full-stack showcase

A small recipe app that exercises the current free Microsoft stack end to end, running entirely on your machine:

| Layer | Version | Highlights used here |
|---|---|---|
| Language | **C# 15** | union types, collection-expression arguments, extension members, `field` keyword |
| Runtime | **.NET 11** (SDK 11.0.101) | |
| Web | **ASP.NET Core 11** on **Kestrel** | Blazor (static SSR + streaming, Interactive Server, `[PersistentState]`, nested validation, `NotFound()`), Minimal APIs (built-in validation, TypedResults, Server-Sent Events, OpenAPI 3.2 + Scalar), Identity with **passkeys** |
| Data | **EF Core 11** | complex collections stored as JSON, named query filters, `LeftJoin`, `ExecuteUpdateAsync`, `VectorDistance` |
| Database | **SQL Server 2025 Express LocalDB** | native `vector(256)` + `VECTOR_DISTANCE`, native `json` type |
| Orchestration | **Aspire 17** | dashboard with traces, logs and metrics; OpenTelemetry; health checks |

## Prerequisites (Windows)

- .NET SDK **11.0.101** or newer (`dotnet --list-sdks`)
- SQL Server 2025 LocalDB, instance `MSSQLLocalDB` (`sqllocaldb info`). Docker is **not** required.

## Run

```powershell
cd RecipeBox
dotnet tool restore                                   # local dotnet-ef

# Option A: the app on its own
dotnet run --project src/RecipeBox.Web --launch-profile https
#   → https://localhost:7032

# Option B: through Aspire (app + dashboard)
dotnet run --project src/RecipeBox.AppHost --launch-profile http
#   → the console prints the dashboard URL (with a login token); the app runs on http://localhost:5027
```

On first start the app creates the `RecipeBox` database in LocalDB, applies migrations, and seeds 12 recipes plus a demo user:

- **Email:** `demo@recipebox.local`
- **Password:** `Demo!Passw0rd`

## Things to try

- `/recipes?q=spicy chickpea curry`: semantic search ranked by SQL Server `VECTOR_DISTANCE`
- `/recipes/1`: "More like this" (vector nearest neighbours)
- `/recipes/new` (signed in): interactive editor with per-row validation
- `/recipes/trash` (signed in): deleted recipes, restored with a plain form post (no interactive circuit)
- `/activity` in one tab while you browse in another; or `curl -N http://localhost:5027/api/activity`
- `/scalar`: interactive API docs; `/openapi/v1.json`
- `/stack`: every showcased feature and where it lives in the code
- *Account › Passkeys*: register a passkey (Windows Hello and similar)

## Test

```powershell
dotnet test          # 30 tests: unit + integration against a throwaway LocalDB database
```

## Learn the code

[docs/RecipeBox-Code-Walkthrough.pdf](docs/RecipeBox-Code-Walkthrough.pdf) (also [.docx](docs/RecipeBox-Code-Walkthrough.docx) and [.txt](docs/RecipeBox-Code-Walkthrough.txt)) explains every integration block by block and flags each newly available feature with the release that introduced it.

See [HANDOFF.md](HANDOFF.md) for architecture, conventions and known gotchas.
