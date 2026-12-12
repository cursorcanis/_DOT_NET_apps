# HANDOFF: RecipeBox

Context for any engineer or AI agent (any LLM) continuing this project. Read this before changing code.
**Your training data may predate .NET 11 / C# 15 / Aspire 17 / SQL Server 2025.** Everything below was
verified by compiling and running on the dev machine (2026-12-09); trust it over memory.

---

## 0. Resume here (session paused 2026-12-09, evening; continue 2026-12-10)

**Where things stand (updated 2026-12-12):** RecipeBox is complete and pushed. The build has 0 warnings and `dotnet test` passes 30/30.
Since the pause: a code walkthrough (`docs/`, pdf/docx/txt) and the **Trash page** (`/recipes/trash`, the missing UI for the existing trash/restore API).
The interactive editor was verified in a real browser (create → validation → edit → delete → trash → restore).

**What was in progress:** a design-grilling session (skills: `grilling` and `domain-modeling`, run together as `/grill-with-docs`). It
works in rounds: each round asks every question whose prerequisites are settled, with a recommended answer, then waits.
Nothing has been decided or written yet. **No `GLOSSARY.md` or ADRs exist.** Round 1 was asked and is **awaiting the owner's answers**:

- **Q1: What are we grilling?** (a) the RecipeBox domain as built (sharpen terms such as Recipe, Author, Tag, Cuisine,
  Trash and Match; pressure-test rules such as who can edit, what a duplicate title is, and what delete means); (b) a next feature for RecipeBox (§9);
  (c) a new app in this repo. *Recommended:* (a) first, then a feature.
- **Q2: Where do the glossary and ADRs live?** The repo will hold several unrelated apps. *Recommended:* one context per app:
  a root `GLOSSARY-MAP.md` listing apps, plus `RecipeBox/GLOSSARY.md` and `RecipeBox/docs/adr/`, with repo-wide ADRs in the root `docs/adr/`.
  If accepted, update `docs/agents/domain.md` (it currently describes a single context at the repo root).

**To resume:** re-ask round 1 (or take the owner's answers), then compute the next round. Rules for the session:
- Write a glossary term into `GLOSSARY.md` as soon as it's resolved: no implementation details, and use the "_Avoid_" synonyms format.
- Offer an ADR only when the decision is hard to reverse, would surprise a reader, and came from a real trade-off.
- Look facts up in the code yourself; put only decisions to the owner.
- Don't implement anything until the owner confirms a shared understanding.

Likely round-2 topics after (a), as seeds rather than decisions:
- Is "Author" the same as "User"?
- Can a recipe have several authors, or be forked or copied?
- Should "Cuisine" be free text or a fixed list?
- Do tags have a canonical form, and should "veggie" merge into "vegetarian"?
- Does "Delete" mean trash (restorable) or gone? Is there a purge or retention period?
- Is a "View" counted per page load, as now, or per person?
- Are titles unique globally, as now, or per author?

---

## 1. Goal

A showcase app highlighting the **latest free Microsoft stack**, runnable locally with no cloud and no Docker:
.NET 11 + C# 15, ASP.NET Core 11 (Blazor + Minimal APIs on Kestrel), EF Core 11, SQL Server 2025 LocalDB,
Aspire 17. The domain (recipes) is deliberately simple; the point is the features. When adding something,
prefer features that are **new in the latest versions** and record them on the `/stack` page.

## 2. Status

- Done and working: everything in README "Things to try". `dotnet build` has 0 warnings. `dotnet test` passes 30/30.
- Verified manually: the web app standalone (http :5027 / https :7032) and through the Aspire AppHost (dashboard works).
- Verified in a real browser (Chrome, 2026-12-12): sign-in; the interactive editor (add/remove ingredient rows, per-row validation,
  create, edit with persisted state, in-page delete confirmation); the Trash page restore. No console errors.
- Not verified: passkey registration (needs a person at Windows Hello or a security key; it is untouched template code).
- Leftover test data in the local dev database: a recipe "Browser Test Pesto Pasta" (id 13) created during that browser test.

## 3. Verified environment and versions

| Thing | Version | Notes |
|---|---|---|
| .NET SDK | 11.0.101 | pinned in `global.json` (rollForward latestFeature) |
| C# | 15 | `<LangVersion>15</LangVersion>` in `Directory.Build.props` |
| EF Core / ASP.NET Core packages | 11.0.1 | |
| Microsoft.Extensions.* (AI, HybridCache, Resilience, ServiceDiscovery) | 11.1.0 | |
| Aspire.Hosting.AppHost / Aspire.Hosting.Dotnet | 17.0.1 | |
| OpenTelemetry.* | 1.21.0 | |
| xunit.v3 / runner | 4.0.4 / 4.0.2 | runs on Microsoft.Testing.Platform |
| Scalar.AspNetCore | 3.4.4 | |
| SQL Server | 2025 RTM-CU3 (17.0.4025.3) Express LocalDB, instance `MSSQLLocalDB` | |
| dotnet-ef | 11.0.1 | **local** tool (`dotnet-tools.json`): run `dotnet tool restore` |

All package versions live in **`Directory.Packages.props`** (Central Package Management). Never put
`Version=` on a `<PackageReference>`; add a `<PackageVersion>` there instead.

## 4. Layout

```
RecipeBox/
├─ RecipeBox.slnx                    # XML solution (edit by hand if `dotnet sln add` misbehaves, see §7)
├─ global.json                       # SDK pin + MTP test runner opt-in
├─ Directory.Build.props             # net11.0, C# 15, nullable, CPM on
├─ Directory.Packages.props          # every package version
├─ dotnet-tools.json                 # dotnet-ef
├─ src/
│  ├─ RecipeBox.AppHost/             # Aspire 17 AppHost (plain Microsoft.NET.Sdk, AddDotnetProject by path)
│  ├─ RecipeBox.ServiceDefaults/     # OpenTelemetry, health checks (/health, /alive), resilience
│  └─ RecipeBox.Web/                 # the app (Blazor + API + EF + Identity)
│     ├─ Program.cs                  # composition root, read this first
│     ├─ Domain/                     # Recipe entity, Ingredient value object, C# 14 extension members, C# 15 unions
│     ├─ Data/                       # ApplicationDbContext, Migrations/, DatabaseInitializer (migrate+seed), SeedData
│     ├─ Recipes/                    # RecipeService (all reads/writes), RecipeEndpoints (Minimal API), Contracts (DTOs/inputs), ActivityFeed
│     ├─ Search/                     # HashingEmbeddingGenerator (offline IEmbeddingGenerator)
│     └─ Components/                 # Blazor: Pages/{Home,Stack,LiveActivity,Recipes/{Index,Details,Edit,Trash}}, Shared/RecipeCard, Account/ (Identity template)
├─ tests/RecipeBox.Tests/            # xunit v3: unit tests + WebApplicationFactory integration tests on real LocalDB
└─ docs/
   ├─ RecipeBox-Code-Walkthrough.{pdf,docx,txt}   # block-by-block guide + new-feature index (generated)
   └─ _build/                        # generator: content.mjs (text), build-docs.mjs (docx/txt), export-pdf.ps1 (Word → pdf)
```

## 5. Architecture and key decisions

- **One service, two front doors.** `RecipeService` is the only code that touches recipes. Blazor pages and the
  Minimal API both call it. Keep business rules there.
- **DbContext factory.** The service uses `IDbContextFactory<ApplicationDbContext>`, one short-lived context per
  operation, because Blazor Server circuits are long-lived. `AddDbContextFactory` also registers a scoped context
  for Identity.
- **Write outcomes are C# 15 unions** (`Domain/Outcomes.cs`): `SaveOutcome(Saved, RecipeNotFound, DuplicateTitle, NotOwner)`
  and `DeleteOutcome(Deleted, RecipeNotFound, NotOwner)`. Consumers use exhaustive `switch` expressions with **no `_` arm**,
  so adding a case breaks the build until every consumer handles it. Keep it that way.
- **Embeddings.** `HashingEmbeddingGenerator` implements `IEmbeddingGenerator<string, Embedding<float>>`
  (Microsoft.Extensions.AI) using feature hashing: deterministic, offline, 256 dims. It matches shared words, not meaning.
  To use a real model, register a different `IEmbeddingGenerator` in `Program.cs`. If the dimension count differs, change
  `Recipe.EmbeddingDimensions`, add a migration, and set `Embedding` to null in existing rows; `DatabaseInitializer`
  backfills missing embeddings on startup. (Ollama appears to be installed on the dev machine.)
- **Search.** `RecipeQuery.Text` set → embed the text, then `EF.Functions.VectorDistance("cosine", ...)` → SQL `VECTOR_DISTANCE`, with a cutoff of
  `RecipeService.MaxSearchDistance` (0.92). No text → newest first.
- **Storage.** `Ingredients` is a complex collection with `.ToJson()`. `Steps` and `Tags` are primitive collections. All three are native
  `json` columns because of `UseCompatibilityLevel(170)`. `Embedding` is `vector(256)`. Titles are unique among non-deleted
  rows (filtered index).
- **Soft delete** uses a *named* query filter `"SoftDelete"`. The trash and restore endpoints use `IgnoreQueryFilters(["SoftDelete"])`.
- **Caching.** HybridCache holds stats and similar-recipes results, tagged `"recipes"`. Every write calls `RemoveByTagAsync("recipes")`.
  Recipe details are deliberately not cached, so the view count stays exact.
- **Auth.** Identity (template) with cookies, passkeys and schema v3. API writes use `RequireAuthorization()`; in the browser the
  same cookie works from `/scalar`. Only the author can update or delete. Seeded recipes belong to the demo user.
- **Errors.** `/api/*` gets problem+json from `UseStatusCodePages()`; pages get the Blazor `/not-found` page (see §7, gotcha 7).
- **Live activity.** `ActivityFeed` is an in-process singleton pub/sub built on bounded channels. It feeds the `/activity` page and the SSE endpoint `/api/activity`.
  It doesn't scale beyond a single instance; a scale-out version would need Redis or SignalR backplane-style pub/sub.
- **Startup.** `DatabaseInitializer.InitializeAsync` runs on every start: migrate → demo user → seed if empty → backfill embeddings.

## 6. Commands

```powershell
dotnet tool restore
dotnet build                                                     # expect 0 warnings
dotnet test                                                      # 30 tests; creates and drops RecipeBox_Tests_<guid> databases
dotnet run --project src/RecipeBox.Web --launch-profile http      # http://localhost:5027
dotnet run --project src/RecipeBox.AppHost --launch-profile http  # Aspire dashboard URL printed in the console
dotnet ef migrations add <Name> -p src/RecipeBox.Web -o Data/Migrations
sqllocaldb start MSSQLLocalDB
sqlcmd -S "(localdb)\MSSQLLocalDB" -d RecipeBox -Q "SELECT TOP 5 Title, VECTOR_DISTANCE('cosine', Embedding, Embedding) FROM Recipes"
```

To reset the database: `sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE RecipeBox"`, then start the app.

## 7. Gotchas found while building (each one cost a failed build or test)

1. **C# 15 unions**: `public union SaveOutcome(Saved, NotFound);`. Case values convert implicitly; switches over them are exhaustive.
   **Dictionary expressions (`["a": 1]`) do NOT compile** in this SDK. Collection-expression args `[with(capacity: n), ...]` do.
2. **`SqlVector<float>` is a struct**, so a nullable column is `SqlVector<float>?`. In LINQ write `r.Embedding!.Value`, otherwise
   `VectorDistance<T>` type inference fails.
3. **EF can't translate** `SelectMany(r => r.Tags).GroupBy(...)` over a primitive JSON collection. Use
   `Database.SqlQuery<T>($"... CROSS APPLY OPENJSON(...)")`, as in `GetStatsAsync`. `r.Tags.Contains(x)` does translate.
4. **Aspire 17:** `Sdk="Aspire.AppHost.Sdk"` is obsolete (warning ASPIRE012). The AppHost is a plain `Microsoft.NET.Sdk` exe that references
   `Aspire.Hosting.AppHost` + `Aspire.Hosting.Dotnet` and calls `builder.AddDotnetProject("web", "../RecipeBox.Web/RecipeBox.Web.csproj")`.
   There are no generated `Projects.*` types. The first run writes `src/RecipeBox.AppHost/aspire.config.json` (committed).
5. **`dotnet test` on the .NET 10+ SDK** fails with VSTest. `global.json` has `"test": { "runner": "Microsoft.Testing.Platform" }`.
   xunit v3 test projects need `<OutputType>Exe</OutputType>`.
6. **.NET 11:** `EditContext.Validate()` is obsolete; use `await editContext.ValidateAsync()`.
7. **`UseStatusCodePagesWithReExecute`** re-runs a failed request against a Blazor page **using the original HTTP method**, so an API
   PUT that returned 403 became 405. It is now applied only outside `/api`.
8. **TestServer + SSE:** response headers arrive only when the first event is written. Start generating events
   *before* awaiting `GetAsync(..., ResponseHeadersRead)`, or the test deadlocks.
9. **Naming:** a Razor page called `Activity` collides with `System.Diagnostics.Activity` in the template's `Error.razor`.
   The page is named `LiveActivity`.
10. **`dotnet sln add`** left `RecipeBox.slnx` empty. The file is now edited by hand; it's simple XML.
11. The OpenAPI document comes out as **3.2.0** by default in ASP.NET Core 11.
12. A missing Blazor page uses `NavigationManager.NotFound()`, which renders the Router's `NotFoundPage` with a real 404. It needs
    `<BlazorDisableThrowNavigationException>true` (already set).
13. `RecipeSummaryDto` and other enum-bearing JSON use string enums (`ConfigureHttpJsonOptions` + `JsonStringEnumConverter`).
    Tests must deserialize with a matching converter.

## 8. Conventions

- File-scoped namespaces, primary constructors, collection expressions, nullable enabled. Keep the build at **0 warnings**.
- Comment *why* and *which new feature* a construct shows; the `/stack` page is the feature index. Update it when you add one.
- Integration tests use `RecipeBoxAppFactory` (real LocalDB, header auth `X-Test-User: <userId>`). Use unique titles in tests
  because classes share a database.
- Git: the repo root is `_NET_test_apps` → https://github.com/cursorcanis/_DOT_NET_apps (branch `main`). Several apps may live
  side by side, and this one is in `RecipeBox/`. The owner wants finished work committed and pushed to `main`.
- **The code walkthrough is generated.** Edit `docs/_build/content.mjs`, never the .docx/.pdf/.txt. Code excerpts are read from source by anchor text,
  so after changing code run `cd docs/_build && npm install && node build-docs.mjs && pwsh ./export-pdf.ps1` (needs Microsoft Word for the PDF).
  A missing anchor fails the build: update the anchor in content.mjs, and the explanation if the code's meaning changed.
  Word's COM server crashes on `Repaginate()`/`ComputeStatistics()` for this document; the export script avoids them.
- Agent-skill config (issue tracker = GitHub Issues, triage labels) is in the repo root `CLAUDE.md` and `docs/agents/`.

## 9. Suggested next steps

1. A real embedding model via Ollama or Azure OpenAI behind `IEmbeddingGenerator` (keep the hashing one as the offline fallback).
2. A **Blazor WebAssembly / Auto** render-mode page, for example an offline-capable shopping list, to show the client side.
3. Playwright end-to-end tests that automate the browser check above (editor, trash) in CI.
4. An optional Docker path: `builder.AddSqlServer(...)` in the AppHost when Docker is running, with LocalDB as the default.
5. GitHub Actions CI on `windows-latest`. LocalDB may need installing on the runner, or point tests at a SQL container.
6. A vector index (`CREATE VECTOR INDEX`, DiskANN) once there are enough rows for it to matter.
