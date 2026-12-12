// Content of the RecipeBox code walkthrough. Every code block is excerpted from the live
// source by anchor text (see excerpt() in build-docs.mjs), so the document can't silently drift
// from the code: if an anchor no longer matches, the build fails.
//
// Block types: h1 | h2 | h3 | p | bullets | code | new | note | table | pagebreak
// Inline markup inside text: `code` and **bold**.

export const meta = {
  title: "RecipeBox — Code Walkthrough & New-Feature Guide",
  subtitle: ".NET 11 · C# 15 · ASP.NET Core 11 · EF Core 11 · SQL Server 2025 · Aspire 17",
  audience: "Written for developers who know C# and ASP.NET Core basics but have not yet used the newest releases.",
};

/** @param {(file:string, from:string, to?:string, opts?:object)=>object} ex */
export function buildContent(ex, migrationFile) {
  const NEW = (label, text) => ({ type: "new", label, text });
  const P = (text) => ({ type: "p", text });
  const B = (...items) => ({ type: "bullets", items });
  const H1 = (text) => ({ type: "h1", text });
  const H2 = (text) => ({ type: "h2", text });
  const H3 = (text) => ({ type: "h3", text });
  const NOTE = (text) => ({ type: "note", text });

  return [
    // ------------------------------------------------------------------------------------------
    H1("1. How to read this guide"),
    P("RecipeBox is a small recipe application whose real purpose is to exercise the newest free Microsoft stack end to end on one machine. This guide walks through the code **project by project and block by block**. Each code block is copied verbatim from the source (file name and line numbers are given above it), its own comments are kept, and an explanation follows it."),
    P("Whenever a block uses a feature that is new in a recent release, a highlighted **NEW** callout names the feature and the release that introduced it. Section 13 collects every one of those features into a single index."),
    { type: "table", head: ["Layer", "Version used", "Role in the app"], widths: [2200, 2600, 4560], rows: [
      ["Language", "C# 15", "Union types, collection-expression arguments; plus C# 14 extension members and the `field` keyword"],
      ["Runtime / SDK", ".NET 11 (SDK 11.0.101)", "Target framework `net11.0` for every project"],
      ["Web framework", "ASP.NET Core 11 on Kestrel", "Blazor pages and a Minimal API in one process"],
      ["Data access", "EF Core 11.0.1", "ORM, migrations, LINQ to SQL translation"],
      ["Database", "SQL Server 2025 Express LocalDB", "Native `vector` and `json` column types"],
      ["Orchestration", "Aspire 17.0.1", "AppHost, dashboard, OpenTelemetry"],
      ["AI abstraction", "Microsoft.Extensions.AI 11.1.0", "`IEmbeddingGenerator` for embeddings"],
      ["Tests", "xunit v3 on Microsoft.Testing.Platform", "Unit and integration tests against real LocalDB"],
    ]},
    NOTE("Version labels in the NEW callouts give the release where a feature first became available (for example “.NET 10”). The app targets .NET 11, so it can use everything from earlier releases too."),

    // ------------------------------------------------------------------------------------------
    H1("2. Architecture at a glance"),
    P("Everything runs in one ASP.NET Core process hosted by **Kestrel**, the cross-platform web server built into .NET. A request takes one of two front doors, and both converge on the same service:"),
    { type: "code", file: "(diagram)", caption: "Request flow", code:
`Browser ──► Kestrel ──┬─► Blazor components (HTML pages, SignalR for interactive ones)
                      │                     │
                      └─► Minimal API (/api/*, JSON, SSE)
                                            │
                                            ▼
                                   RecipeService  ◄── HybridCache, ActivityFeed,
                                            │          IEmbeddingGenerator
                                            ▼
                         EF Core 11 (DbContext per operation)
                                            │
                                            ▼
                 SQL Server 2025 LocalDB  (vector(256) + json columns)

Aspire AppHost ──► starts the web app, injects the connection string,
                   and receives its OpenTelemetry (traces, logs, metrics)` },
    { type: "table", head: ["Project", "Kind", "Responsibility"], widths: [3000, 1900, 4460], rows: [
      ["src/RecipeBox.AppHost", "Aspire AppHost (console exe)", "Starts the web app and the Aspire dashboard; supplies configuration"],
      ["src/RecipeBox.ServiceDefaults", "Class library", "Shared OpenTelemetry, health-check and resilience setup"],
      ["src/RecipeBox.Web", "ASP.NET Core web app", "Blazor UI, Minimal API, EF Core, Identity, domain and services"],
      ["tests/RecipeBox.Tests", "xunit v3 test exe", "Unit tests and in-memory-server integration tests"],
    ]},
    P("Inside **RecipeBox.Web** the folders follow the request flow: `Components/` (Blazor UI), `Recipes/` (service, API endpoints, DTOs, live feed), `Domain/` (entity, value object, union outcomes), `Data/` (DbContext, migrations, seeding) and `Search/` (embedding generator)."),

    // ------------------------------------------------------------------------------------------
    H1("3. Solution and build configuration"),
    P("Four small files at the solution root configure every project at once. They are worth reading first because they explain why the individual project files are so short."),

    H2("3.1 global.json — SDK pin and test runner"),
    ex("global.json", "{", "=}"),
    B(
      "`sdk.version` pins the .NET SDK to 11.0.101; `rollForward: latestFeature` allows newer patch/feature bands of SDK 11 but never a different major version.",
      "`test.runner` switches `dotnet test` to **Microsoft.Testing.Platform (MTP)**. Without this, the .NET 10+ SDK refuses to run the xunit v3 tests through the legacy VSTest path.",
    ),
    NEW(".NET 10 SDK", "The `test` section in global.json selects the new `dotnet test` experience built on Microsoft.Testing.Platform."),

    H2("3.2 Directory.Build.props — shared compiler settings"),
    ex("Directory.Build.props", "<Project>", "</Project>"),
    B(
      "MSBuild imports this file automatically into every project below the folder, so no project repeats these settings.",
      "`LangVersion 15` pins C# 15 explicitly; the showcase depends on C# 15 syntax (unions), so an accidental downgrade fails the build loudly.",
      "`ManagePackageVersionsCentrally` turns on Central Package Management (next section).",
    ),

    H2("3.3 Directory.Packages.props — Central Package Management"),
    ex("Directory.Packages.props", "<Project>", "</Project>"),
    B(
      "Every NuGet version lives here, once. Project files then write `<PackageReference Include=\"...\" />` with no `Version` attribute.",
      "Groups are labelled by layer, so upgrading “all of EF Core” or “all of Aspire” is a one-place edit.",
    ),

    H2("3.4 RecipeBox.slnx — the XML solution format"),
    ex("RecipeBox.slnx", "<Solution>", "</Solution>"),
    P("`.slnx` replaces the old GUID-heavy `.sln` format with readable XML. Folders group projects; `File` entries show loose files in the IDE."),
    NEW(".NET 9 SDK (9.0.200)", "The `.slnx` solution format; `dotnet new sln` creates it by default in .NET 10+."),

    // ------------------------------------------------------------------------------------------
    H1("4. Aspire: orchestration and service defaults"),
    P("**Aspire** is Microsoft's stack for running and observing multi-part .NET apps locally. The **AppHost** describes the pieces of the app in C#; `dotnet run` on it starts every piece plus a dashboard that shows logs, traces and metrics. **ServiceDefaults** is a library each service calls to opt into the same telemetry and health conventions."),

    H2("4.1 The AppHost project file"),
    ex("src/RecipeBox.AppHost/RecipeBox.AppHost.csproj", "<Project", "</Project>"),
    B(
      "Aspire 17 AppHosts are plain `Microsoft.NET.Sdk` console apps. The older `Aspire.AppHost.Sdk` is obsolete (build warning ASPIRE012).",
      "`Aspire.Hosting.AppHost` provides the builder API; `Aspire.Hosting.Dotnet` provides `AddDotnetProject`.",
      "There is deliberately **no ProjectReference** to the web app: the AppHost refers to it by path (next block).",
    ),
    NEW("Aspire 17", "AppHost as a plain SDK project, with .NET projects added by file path through `AddDotnetProject` instead of the generated `Projects.*` types."),

    H2("4.2 AppHost.cs — describing the app"),
    ex("src/RecipeBox.AppHost/AppHost.cs", "// Aspire AppHost", "builder.Build().Run();"),
    B(
      "`AddConnectionString(\"recipebox\")` declares a resource whose value comes from the AppHost's configuration (`appsettings.json` → `ConnectionStrings:recipebox`). LocalDB runs on the host, so no container is needed.",
      "`AddDotnetProject(\"web\", path)` registers the web app as a resource called `web`.",
      "`.WithReference(database)` injects the connection string into the web process as the environment variable `ConnectionStrings__recipebox`, which ASP.NET Core configuration reads as `ConnectionStrings:recipebox`.",
      "`.WithExternalHttpEndpoints()` marks the app's HTTP endpoints as reachable from outside, so the dashboard links to them.",
    ),

    H2("4.3 ServiceDefaults — AddServiceDefaults"),
    ex("src/RecipeBox.ServiceDefaults/Extensions.cs", "public static TBuilder AddServiceDefaults", "        return builder;"),
    B(
      "A generic extension on `IHostApplicationBuilder`, so it works for web apps and worker services alike.",
      "`AddServiceDiscovery` lets HTTP clients resolve logical names (such as `http://web`) to real addresses supplied by Aspire.",
      "`AddStandardResilienceHandler` gives every `HttpClient` retries, timeouts and a circuit breaker by default.",
    ),

    H2("4.4 ServiceDefaults — OpenTelemetry"),
    ex("src/RecipeBox.ServiceDefaults/Extensions.cs", "builder.Services.AddOpenTelemetry()", "builder.Services.AddOpenTelemetry().UseOtlpExporter();"),
    B(
      "**Metrics**: ASP.NET Core request metrics, HttpClient metrics, .NET runtime metrics (GC, thread pool) and the app's own `RecipeBox` meter.",
      "**Tracing**: incoming requests, outgoing HTTP, **SQL commands** (via SqlClient instrumentation) and the custom `RecipeBox` ActivitySource used by RecipeService. Health-probe requests are filtered out to keep traces readable.",
      "`UseOtlpExporter()` is only enabled when the AppHost has provided `OTEL_EXPORTER_OTLP_ENDPOINT`; run standalone, the app exports nothing and pays no cost.",
    ),

    H2("4.5 ServiceDefaults — health endpoints"),
    ex("src/RecipeBox.ServiceDefaults/Extensions.cs", "public static WebApplication MapDefaultEndpoints", "        return app;"),
    P("`/health` runs every registered check; `/alive` runs only checks tagged `live`. They are mapped in Development only, because health details can leak information in production."),

    // ------------------------------------------------------------------------------------------
    H1("5. Program.cs — the composition root"),
    P("`Program.cs` in RecipeBox.Web wires every integration together. It uses top-level statements: the first half registers services in the dependency-injection container, the second half builds the HTTP pipeline."),

    H2("5.1 Builder and Aspire defaults"),
    ex("src/RecipeBox.Web/Program.cs", "var builder = WebApplication.CreateBuilder(args);", "builder.AddServiceDefaults();"),
    P("`CreateBuilder` sets up Kestrel, configuration (appsettings, environment variables, user secrets) and logging. `AddServiceDefaults()` is the method from section 4.3."),

    H2("5.2 Blazor"),
    ex("src/RecipeBox.Web/Program.cs", "// ---- Blazor", ".AddInteractiveServerComponents();"),
    P("`AddRazorComponents` enables Blazor components rendered on the server as plain HTML (static SSR). `AddInteractiveServerComponents` additionally allows chosen components to become interactive over a SignalR WebSocket connection (a “circuit”)."),

    H2("5.3 Authentication"),
    ex("src/RecipeBox.Web/Program.cs", "// ---- Identity", "builder.Services.AddAuthorization();"),
    B(
      "`AddCascadingAuthenticationState` makes the signed-in user available to every Blazor component (used by `<AuthorizeView>` and the editor).",
      "`IdentityRevalidatingAuthenticationStateProvider` periodically re-checks the user's security stamp for long-lived interactive circuits.",
      "`AddIdentityCookies` registers the cookie schemes ASP.NET Core Identity uses for sign-in.",
    ),

    H2("5.4 EF Core on SQL Server 2025"),
    ex("src/RecipeBox.Web/Program.cs", "// ---- EF Core 11", "builder.Services.AddDatabaseDeveloperPageExceptionFilter();"),
    B(
      "The connection string is required: the app fails fast with a clear message rather than at the first query.",
      "`AddDbContextFactory` registers `IDbContextFactory<ApplicationDbContext>`. Services create one short-lived context per operation, which is the safe pattern for Blazor Server where a circuit lives for minutes or hours. It also registers the context as scoped, which Identity needs.",
      "`UseCompatibilityLevel(170)` tells EF Core it is talking to SQL Server 2025. At level 170 EF maps JSON data to the native `json` column type instead of `nvarchar(max)`.",
      "`EnableRetryOnFailure` retries transient SQL errors (for example while LocalDB is still starting).",
    ),
    NEW("EF Core 10 + SQL Server 2025", "Compatibility level 170 unlocks the native `json` data type in EF's SQL generation and migrations."),

    H2("5.5 ASP.NET Core Identity with passkeys"),
    ex("src/RecipeBox.Web/Program.cs", "builder.Services.AddIdentityCore<ApplicationUser>", "IdentityNoOpEmailSender>();"),
    B(
      "`RequireConfirmedAccount` means new registrations must confirm their email. In development the no-op email sender shows the confirmation link on screen instead of sending mail.",
      "`IdentitySchemaVersions.Version3` is the Identity database schema that includes a table for **passkeys** (WebAuthn credentials such as Windows Hello or a phone).",
    ),
    NEW(".NET 10", "Passkey (WebAuthn) sign-in built into ASP.NET Core Identity and the Blazor template, stored via Identity schema version 3."),

    H2("5.6 Application services"),
    ex("src/RecipeBox.Web/Program.cs", "// ---- App services", "AddScoped<RecipeService>();"),
    B(
      "**HybridCache** is a two-level cache: in-process memory (L1), plus an optional distributed cache such as Redis (L2) if one is registered. It also prevents a “cache stampede”: concurrent callers for the same key share one factory call.",
      "**TimeProvider** abstracts the clock so tests could substitute a fake time source.",
      "**ActivityFeed** is a singleton because all users share one live feed.",
      "**IEmbeddingGenerator** is the Microsoft.Extensions.AI abstraction. Swapping the offline hashing generator for a real model (Ollama, Azure OpenAI) is a change to this one line.",
    ),
    NEW(".NET 9", "`HybridCache` (Microsoft.Extensions.Caching.Hybrid): stampede protection, tag-based invalidation and optional L2 in one API."),
    NEW(".NET 8", "`TimeProvider` as the standard abstraction for time."),

    H2("5.7 Minimal API plumbing"),
    ex("src/RecipeBox.Web/Program.cs", "// ---- Minimal API plumbing", "=});"),
    B(
      "`AddValidation()` turns on **built-in validation**: a source generator finds the types used as endpoint parameters and validates their DataAnnotations (`[Required]`, `[Range]`…) before the handler runs, returning a 400 ValidationProblem on failure. Blazor forms use the same registration for nested validation.",
      "`AddProblemDetails()` produces RFC 9457 `application/problem+json` error bodies.",
      "`JsonStringEnumConverter` serializes enums such as `Difficulty` as \"Easy\" rather than 0.",
      "`AddOpenApi` enables the built-in OpenAPI document generator; the document transformer sets the title and description.",
    ),
    NEW(".NET 10", "Built-in Minimal API validation via `AddValidation()` and a source generator, with no third-party library."),
    NEW(".NET 9", "Built-in OpenAPI document generation (Microsoft.AspNetCore.OpenApi), replacing Swashbuckle in the templates. In ASP.NET Core 11 the generated document declares **OpenAPI 3.2**."),

    H2("5.8 Startup tasks and middleware"),
    ex("src/RecipeBox.Web/Program.cs", "var app = builder.Build();", "app.UseAntiforgery();"),
    B(
      "`DatabaseInitializer.InitializeAsync` runs before the app accepts requests: migrate, seed, backfill embeddings (section 7.3).",
      "The two `UseWhen` branches split error handling: API calls get problem+json bodies, page requests are re-executed against the Blazor `/not-found` page. Without the split, re-executing a failed PUT against a page turned a 403 into a misleading 405.",
      "`UseAntiforgery` validates the anti-forgery token on form posts (Blazor forms include it automatically).",
    ),

    H2("5.9 Endpoint mapping"),
    ex("src/RecipeBox.Web/Program.cs", "app.MapStaticAssets();", "public partial class Program;"),
    B(
      "`MapStaticAssets` serves files from wwwroot with build-time compression (gzip/brotli) and content-hash fingerprinting for long-lived caching.",
      "`MapOpenApi` serves `/openapi/v1.json`; `MapScalarApiReference` serves the interactive Scalar explorer at `/scalar`.",
      "`MapRecipeApi` is the app's own extension method (section 9.4). `MapRazorComponents<App>` maps every Blazor page.",
      "`public partial class Program;` makes the implicit Program class visible to the test project's `WebApplicationFactory<Program>`.",
    ),
    NEW(".NET 9", "`MapStaticAssets()` with build-time compression and fingerprinted URLs."),

    // ------------------------------------------------------------------------------------------
    H1("6. The domain model"),
    H2("6.1 The Recipe entity and the `field` keyword"),
    ex("src/RecipeBox.Web/Domain/Recipe.cs", "public class Recipe", "public Difficulty Difficulty { get; set; }"),
    B(
      "`required` (C# 11) forces every `new Recipe { … }` to set `Title`.",
      "Inside the `set` accessor, `field` refers to the compiler-generated backing field. The property trims input on every assignment without a hand-written private field.",
    ),
    NEW("C# 14", "The `field` keyword: property accessors can reference the auto-generated backing field."),

    H2("6.2 Storage-shaped properties"),
    ex("src/RecipeBox.Web/Domain/Recipe.cs", "public List<Ingredient> Ingredients", "public DateTimeOffset UpdatedAt"),
    B(
      "`Ingredients`, `Steps` and `Tags` become **JSON columns** (configured in section 7.1).",
      "`Embedding` is a `SqlVector<float>?`, the SqlClient type for SQL Server's `vector`. Note that `SqlVector<T>` is a **struct**, so the property is a nullable value type.",
      "`IsDeleted` implements soft delete; `ViewCount` is incremented atomically in SQL (section 9.2).",
    ),

    H2("6.3 The Ingredient value object"),
    ex("src/RecipeBox.Web/Domain/Recipe.cs", "public sealed record Ingredient", "=}"),
    P("A record with `init` setters: immutable after creation and compared by value. EF Core maps it as a **complex type**: it has no identity or table of its own and lives inside its recipe's JSON column."),

    H2("6.4 Extension members"),
    ex("src/RecipeBox.Web/Domain/RecipeExtensions.cs", "extension(Recipe recipe)", "<    extension(Ingredient ingredient)"),
    ex("src/RecipeBox.Web/Domain/RecipeExtensions.cs", "extension(int minutes)", "        };"),
    B(
      "An `extension(Recipe recipe) { … }` block declares members that appear on `Recipe` as if defined there. These are **extension properties**: they're used as `recipe.TotalMinutes` and `recipe.EmbeddingText`, with no parentheses.",
      "The same works on built-in types: `75.AsDuration` returns \"1 h 15 min\". The switch uses relational patterns (`<= 0`, `< 60`).",
      "These run in memory only; EF Core cannot translate them to SQL, so queries spell out `PrepMinutes + CookMinutes` explicitly.",
    ),
    NEW("C# 14", "Extension members: extension properties (and static extension members) declared in `extension(...)` blocks."),

    H2("6.5 Union types for outcomes"),
    ex("src/RecipeBox.Web/Domain/Outcomes.cs", "public sealed record Saved", "public union DeleteOutcome"),
    B(
      "`public union SaveOutcome(Saved, RecipeNotFound, DuplicateTitle, NotOwner);` declares a type whose value is **exactly one** of the listed case types.",
      "Each case converts implicitly: a method returning `SaveOutcome` can simply `return new DuplicateTitle(title);`.",
      "A `switch` over a union is **exhaustive**: the compiler knows every case, so no `_ =>` default arm is needed. If someone adds a fifth case, every switch that does not handle it stops compiling. That is the reason to use unions here instead of exceptions or a status enum.",
      "The same case type (`RecipeNotFound`) can belong to several unions.",
    ),
    NEW("C# 15", "Union types: `union Name(CaseA, CaseB, …)`, with implicit case conversions and exhaustive pattern matching."),

    // ------------------------------------------------------------------------------------------
    H1("7. Data layer: EF Core 11 on SQL Server 2025"),
    H2("7.1 ApplicationDbContext — the mapping"),
    ex("src/RecipeBox.Web/Data/ApplicationDbContext.cs", "public const string SoftDeleteFilter", "recipe.HasQueryFilter(SoftDeleteFilter"),
    B(
      "The context inherits `IdentityDbContext<ApplicationUser>`, so Identity tables and app tables share one database and one migration history.",
      "`HasIndex(r => r.Title).IsUnique().HasFilter(\"[IsDeleted] = 0\")` creates a **filtered unique index**: titles must be unique only among live recipes, so a title in the trash can be reused.",
      "`ComplexCollection(r => r.Ingredients, … ToJson())` stores the whole list of Ingredient value objects as one JSON document per row.",
      "`HasColumnType(\"vector(256)\")` maps the embedding to SQL Server's native vector type with 256 dimensions.",
      "`HasQueryFilter(SoftDeleteFilter, r => !r.IsDeleted)` adds a **named** global filter: every query silently excludes deleted rows, and code can switch off this one filter by name while keeping any others.",
    ),
    NEW("EF Core 10", "Complex types mapped to JSON, including collections of complex types (`ComplexCollection(...).ToJson()`)."),
    NEW("EF Core 10", "Named query filters: several filters per entity, each one disabled individually by name."),
    NEW("SQL Server 2025", "Native `vector(n)` data type, supported by EF Core through `SqlVector<float>`."),

    H2("7.2 The generated migration"),
    ex(migrationFile, "name: \"Recipes\",", "table.PrimaryKey(\"PK_Recipes\""),
    P("This excerpt from the EF-generated migration shows the result of the mapping: `Steps`, `Tags` and `Ingredients` are `json` columns (not `nvarchar(max)`), and `Embedding` is `vector(256)`. Migrations are created with `dotnet ef migrations add <Name> -p src/RecipeBox.Web -o Data/Migrations`, using the repo-local `dotnet-ef` tool."),
    NEW("SQL Server 2025", "Native `json` data type: stored in a binary-optimized format and validated on write."),

    H2("7.3 DatabaseInitializer — migrate, seed, backfill"),
    ex("src/RecipeBox.Web/Data/DatabaseInitializer.cs", "public static async Task InitializeAsync", "logger.LogInformation(\"Generated embeddings"),
    B(
      "`MigrateAsync` creates the LocalDB database on first run and applies any pending migrations; it is safe to call on every start.",
      "A demo user is created with a confirmed email so writes can be tested immediately.",
      "`IgnoreQueryFilters()` (all filters off) is used so that soft-deleted rows also count as “already seeded”.",
      "**Backfill**: any recipe without an embedding gets one. All texts are sent in one batched `GenerateAsync` call through the AI abstraction. That is what makes swapping embedding models safe: null the column, restart, done.",
    ),

    // ------------------------------------------------------------------------------------------
    H1("8. Search: embeddings and vector similarity"),
    P("An **embedding** is a list of numbers (a vector) that represents a piece of text, such that similar texts produce vectors pointing in similar directions. RecipeBox stores one 256-number vector per recipe and asks SQL Server to rank recipes by **cosine distance** to a query vector."),

    H2("8.1 GenerateAsync — the IEmbeddingGenerator contract"),
    ex("src/RecipeBox.Web/Search/HashingEmbeddingGenerator.cs", "public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(", "return Task.FromResult(new GeneratedEmbeddings"),
    B(
      "This is the one method an `IEmbeddingGenerator<string, Embedding<float>>` must implement: many texts in, one embedding per text out.",
      "`[with(capacity: inputs.Count)]` is a collection expression that also passes an argument to the list's constructor, pre-sizing it without falling back to `new List<…>(n)` syntax.",
    ),
    NEW("C# 15", "Collection-expression arguments: `[with(...), elements…]` forwards arguments such as `capacity` or a comparer to the collection's constructor."),
    NEW("Microsoft.Extensions.AI", "`IEmbeddingGenerator<TInput, TEmbedding>`, the standard .NET abstraction implemented by OpenAI, Azure OpenAI, Ollama and other providers."),

    H2("8.2 Embed — feature hashing"),
    ex("src/RecipeBox.Web/Search/HashingEmbeddingGenerator.cs", "internal static float[] Embed(string text)", "        return vector;"),
    B(
      "Text is lower-cased and split into words with a source-generated regex. Stop words (“the”, “and”…) are skipped and simple plurals are folded (“tomatoes” → “tomato”).",
      "Each word, and each 3-letter chunk of it (trigram), is hashed into one of 256 buckets. Trigrams make near-spellings overlap.",
      "The vector is scaled to length 1 (L2-normalised) so cosine distance compares direction only. An empty text gets a fixed unit vector, because cosine distance is undefined for a zero vector.",
      "Limitation, stated plainly: this matches **shared vocabulary, not meaning**. “pasta” will not find “noodles”. It exists so the whole vector pipeline works offline; a real model is a one-line swap.",
    ),

    H2("8.3 Hashing helpers"),
    ex("src/RecipeBox.Web/Search/HashingEmbeddingGenerator.cs", "private static void Accumulate", "private static partial Regex WordPattern();"),
    B(
      "A second bit of the hash chooses a sign (+/-), so unrelated features that collide in a bucket tend to cancel rather than add up.",
      "**FNV-1a** is used instead of `string.GetHashCode()` because the latter is randomized per process. Stored vectors must be reproducible across restarts.",
      "`[GeneratedRegex]` compiles the regular expression at build time.",
    ),
    NEW(".NET 7", "`[GeneratedRegex]` source-generated regular expressions."),

    // ------------------------------------------------------------------------------------------
    H1("9. The Recipes feature"),
    H2("9.1 Contracts — one set of rules for API and UI"),
    ex("src/RecipeBox.Web/Recipes/Contracts.cs", "[ValidatableType]", "public List<string> Tags { get; set; } = [];"),
    B(
      "`RecipeInput` is the write model for both the JSON API and the Blazor editor, so validation rules exist exactly once.",
      "`[ValidatableType]` lets Blazor's `<DataAnnotationsValidator>` walk into **nested objects and collections**: each `IngredientInput` row is validated and gets its own messages. Previously only top-level properties were validated.",
      "For the Minimal API, `AddValidation()` validates the same attributes automatically because `RecipeInput` is an endpoint parameter.",
    ),
    NEW(".NET 10", "`[ValidatableType]` (Microsoft.Extensions.Validation) for nested and collection validation in Blazor forms."),

    H2("9.2 RecipeService"),
    H3("Constructor and dependencies"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "public sealed class RecipeService(", "internal const double MaxSearchDistance"),
    P("A **primary constructor** (C# 12) declares the dependencies inline; they are available throughout the class as parameters. `ActivitySource Telemetry` creates custom spans (for example `recipes.search`) that appear in the Aspire dashboard next to the SQL spans."),

    H3("Semantic search with VECTOR_DISTANCE"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "// Semantic search: embed", "return [.. hits.Select(h => h.Recipe with { Match"),
    B(
      "The query text is embedded with the same generator used for recipes, so both vectors live in the same space.",
      "`EF.Functions.VectorDistance(\"cosine\", r.Embedding!.Value, probe)` is translated by EF Core to SQL Server's `VECTOR_DISTANCE('cosine', …)`. Ranking happens **inside the database**, and only the top rows travel back.",
      "`.Value` is required because `SqlVector<float>?` is a nullable struct.",
      "Distance (0 = identical, 2 = opposite) is turned into a friendly `Match` score (1 − distance) with a `with` expression on the record.",
    ),
    NEW("EF Core 10 + SQL Server 2025", "`EF.Functions.VectorDistance` translated to `VECTOR_DISTANCE` for vector similarity search."),

    H3("Loading one recipe with LeftJoin"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "public async Task<RecipeDto?> GetAsync", "return row is null"),
    P("`LeftJoin` is a first-class LINQ operator: keep every recipe and attach the author if one exists. Before, the same query needed the awkward `GroupJoin` + `SelectMany` + `DefaultIfEmpty` pattern. EF Core translates it to a SQL `LEFT JOIN`."),
    NEW(".NET 10 / EF Core 10", "`LeftJoin` (and `RightJoin`) LINQ operators."),

    H3("Similar recipes, cached"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "public async Task<IReadOnlyList<RecipeSummaryDto>> SimilarAsync", "            cancellationToken: ct);"),
    B(
      "`cache.GetOrCreateAsync(key, factory, tags: …)` returns the cached result or runs the factory once, even under concurrent requests.",
      "The nearest-neighbour query reuses the recipe's own stored embedding as the probe.",
      "The entry is tagged `recipes`; every write calls `RemoveByTagAsync(\"recipes\")`, which invalidates all related entries at once.",
    ),

    H3("Tag statistics from inside a JSON column"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "// Aggregating inside a JSON array column", "\"\"\").ToListAsync(token);"),
    B(
      "EF Core cannot translate `GroupBy` over a flattened JSON primitive collection, so this query uses raw SQL.",
      "`Database.SqlQuery<TagCount>` maps raw SQL results to a type that is **not** an entity.",
      "`CROSS APPLY OPENJSON(r.[Tags])` expands each JSON array into rows, and `GROUP BY` counts them.",
      "The C# raw string literal (`$\"\"\"…\"\"\"`) keeps the SQL readable, and the interpolated value becomes a SQL **parameter**, not concatenated text, so it is safe from injection.",
    ),

    H3("The trash: switching off one named filter"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "public async Task<IReadOnlyList<RecipeSummaryDto>> GetTrashAsync", ".ToListAsync(ct);"),
    P("`IgnoreQueryFilters([ApplicationDbContext.SoftDeleteFilter])` disables only the soft-delete filter for this query. If a second filter is added later (for example multi-tenancy), it stays active."),

    H3("Creating a recipe and returning a union"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "public async Task<SaveOutcome> CreateAsync", "return new Saved((await GetAsync(recipe.Id, ct))!);"),
    B(
      "The method returns `SaveOutcome`; each `return` statement yields one case of the union, with no exceptions used for expected situations.",
      "The title check is optimistic. `TrySaveAsync` also catches the unique-index violation (SQL errors 2601/2627) in case two users race for the same title.",
      "After saving: invalidate the cache and publish a `Created` activity to the live feed.",
    ),

    H3("Soft delete with ExecuteUpdateAsync"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "public async Task<DeleteOutcome> DeleteAsync", "return new Deleted(id);"),
    P("Ownership is checked with a tiny projection, then `ExecuteUpdateAsync` issues one `UPDATE … SET IsDeleted = 1` directly in SQL. No entity is loaded or tracked."),

    H3("Atomic view counter"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "public async Task RecordViewAsync", "}, ct);"),
    P("`ExecuteUpdateAsync` accepts an ordinary statement lambda (with braces), so setters can be added conditionally with `if` statements. Previously the setters had to be one expression-tree chain. The result is a single atomic `SET ViewCount = ViewCount + 1`: concurrent views never lose increments."),
    NEW("EF Core 10", "`ExecuteUpdateAsync` with a regular (non-expression) lambda."),

    H3("Embedding and safe saving"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "internal async Task<SqlVector<float>> EmbedAsync", "return new SqlVector<float>(vector);"),
    ex("src/RecipeBox.Web/Recipes/RecipeService.cs", "/// <summary>Saves, translating", "            return false;"),
    B(
      "`GenerateVectorAsync` is a Microsoft.Extensions.AI convenience method for a single text; it returns `ReadOnlyMemory<float>`, which `SqlVector<float>` wraps.",
      "The exception filter `when (ex.InnerException is SqlException { Number: 2601 or 2627 })` uses a property pattern with an `or` pattern to catch only duplicate-key errors.",
    ),

    H2("9.3 ActivityFeed — live updates"),
    ex("src/RecipeBox.Web/Recipes/ActivityFeed.cs", "private readonly Lock _gate", "lock (_gate) _subscribers.Remove(channel);"),
    B(
      "`System.Threading.Lock` is a dedicated lock type. The C# `lock` statement recognises it and uses its faster `EnterScope` path instead of `Monitor`.",
      "Each subscriber gets a **bounded channel** with `DropOldest`: a slow reader loses old events instead of blocking publishers or growing memory without limit.",
      "`SubscribeAsync` is an async iterator (`IAsyncEnumerable`). `[EnumeratorCancellation]` connects the caller's cancellation token, and `finally` unsubscribes when the client disconnects.",
      "Scope: this is in-process only. Several app instances would need a shared backplane (Redis, Azure SignalR).",
    ),
    NEW(".NET 9 / C# 13", "`System.Threading.Lock` and `lock` statement support for it."),

    H2("9.4 RecipeEndpoints — the Minimal API"),
    H3("Route group and search endpoint"),
    ex("src/RecipeBox.Web/Recipes/RecipeEndpoints.cs", "var api = app.MapGroup(\"/api\")", "and includes a `match` score.\");"),
    P("`MapGroup` shares a prefix and metadata (here the OpenAPI tag) across endpoints. Query-string parameters (`q`, `tag`, `cuisine`, `take`) bind directly to lambda parameters. `WithSummary`/`WithDescription` flow into the OpenAPI document and the Scalar UI."),

    H3("Typed results"),
    ex("src/RecipeBox.Web/Recipes/RecipeEndpoints.cs", "api.MapGet(\"/recipes/{id:int}\", async Task<Results", ".WithName(\"GetRecipe\");"),
    P("`Results<Ok<RecipeDto>, NotFound>` declares every possible response in the signature. The compiler checks the handler, and OpenAPI documents both the 200 and the 404 without extra attributes."),

    H3("Server-Sent Events"),
    ex("src/RecipeBox.Web/Recipes/RecipeEndpoints.cs", "api.MapGet(\"/activity\"", ".WithDescription(\"Try: `curl"),
    P("`TypedResults.ServerSentEvents` streams an `IAsyncEnumerable` as `text/event-stream`: each item is written as an `event: recipe` / `data: {json}` pair as soon as it is produced. Any HTTP client can listen; no SignalR or WebSocket is required."),
    NEW(".NET 10", "`TypedResults.ServerSentEvents` for streaming Server-Sent Events from Minimal APIs."),

    H3("Authenticated writes"),
    ex("src/RecipeBox.Web/Recipes/RecipeEndpoints.cs", "// ---- Writes", ".WithName(\"CreateRecipe\");"),
    B(
      "`RequireAuthorization()` on the group protects every write endpoint at once.",
      "The `RecipeInput` body is validated automatically before the lambda runs (section 5.7). An invalid body never reaches the service.",
      "`user.UserId` is an extension property on `ClaimsPrincipal` (shown below).",
      "For API endpoints, the Identity cookie handler answers 401/403 instead of redirecting to the login page.",
    ),
    NEW(".NET 10", "Cookie authentication returns 401/403 for API endpoints instead of a login redirect."),

    H3("Exhaustive switches over unions"),
    ex("src/RecipeBox.Web/Recipes/RecipeEndpoints.cs", "writes.MapDelete", ".WithSummary(\"Soft-delete a recipe you own\");"),
    ex("src/RecipeBox.Web/Recipes/RecipeEndpoints.cs", "private static Results<Created<RecipeDto>", "=        };"),
    B(
      "Each union case maps to exactly one HTTP result: `Saved` → 201/200, `RecipeNotFound` → 404, `NotOwner` → 403, `DuplicateTitle` → 409 with a ProblemDetails body.",
      "Property patterns (`Saved { Recipe: var r }`) unwrap the case's data, and `when created` picks 201 versus 200.",
      "There is **no `_ =>` arm**. That is deliberate and enforced: a new outcome case cannot be forgotten here.",
    ),

    H3("Extension property on ClaimsPrincipal"),
    ex("src/RecipeBox.Web/Recipes/RecipeEndpoints.cs", "extension(ClaimsPrincipal user)", "?? throw new InvalidOperationException(\"Endpoint requires"),
    P("A C# 14 extension property on a framework type: `user.UserId` reads the Identity user id claim and fails loudly if it's used on an anonymous endpoint by mistake."),

    // ------------------------------------------------------------------------------------------
    H1("10. Blazor UI"),
    P("Blazor components are `.razor` files mixing HTML and C#. Each page chooses a **render mode**. Static SSR pages return plain HTML (fast, no connection kept open). Interactive Server pages keep a SignalR circuit so clicks run C# on the server."),

    H2("10.1 Routes.razor — routing and Not Found"),
    ex("src/RecipeBox.Web/Components/Routes.razor", "<Router", "</Router>"),
    B(
      "`NotFoundPage=\"typeof(Pages.NotFound)\"` designates the component rendered whenever a page calls `NavigationManager.NotFound()` or no route matches.",
      "`AuthorizeRouteView` honours `[Authorize]` on pages and shows `<RedirectToLogin />` to anonymous users.",
    ),
    NEW(".NET 10", "The Router `NotFoundPage` parameter with `NavigationManager.NotFound()`, returning a real 404 status code."),

    H2("10.2 Home — static SSR with streaming"),
    ex("src/RecipeBox.Web/Components/Pages/Home.razor", "@page \"/\"", "@inject RecipeService Recipes"),
    ex("src/RecipeBox.Web/Components/Pages/Home.razor", "@code {", "=}"),
    P("`[StreamRendering]` sends the page shell immediately (with “Loading…” tiles), keeps the HTTP response open, and streams the updated HTML into the same response once `GetStatsAsync` completes. There is no WebSocket and no JavaScript framework involved."),

    H2("10.3 Recipes list — query-string binding and enhanced forms"),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Index.razor", "<form method=\"get\"", "</form>"),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Index.razor", "[SupplyParameterFromQuery(Name = \"q\")]", "results = await Recipes.SearchAsync"),
    B(
      "A plain HTML GET form: results have bookmarkable URLs and work without JavaScript.",
      "`data-enhance` opts the form into **enhanced navigation**: Blazor fetches the new page in the background and patches the DOM, so there is no full reload.",
      "`[SupplyParameterFromQuery]` binds `?q=…&tag=…&cuisine=…` to properties, and `OnParametersSetAsync` re-runs the search when they change.",
    ),

    H2("10.4 Recipe details — NotFound() and ownership"),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Details.razor", "<AuthorizeView>", "</AuthorizeView>"),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Details.razor", "protected override async Task OnInitializedAsync()", "similar = await Recipes.SimilarAsync(Id);"),
    B(
      "`<AuthorizeView>` exposes the signed-in user as `context`; the Edit button renders only for the recipe's author.",
      "`Nav.NotFound()` renders the Router's NotFoundPage **and** sets HTTP status 404. Search engines and tests see a real 404, not a 200 page saying “not found”.",
    ),

    H2("10.5 Recipe editor — interactive, persistent, validated"),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Edit.razor", "@page \"/recipes/new\"", "@inject NavigationManager Nav"),
    B(
      "Two `@page` routes share one component (create and edit); `Id` is null for new recipes.",
      "`@attribute [Authorize]` requires sign-in. `@rendermode InteractiveServer` makes this page interactive: buttons such as “+ Add ingredient” run C# on the server over SignalR.",
    ),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Edit.razor", "[CascadingParameter] private Task<AuthenticationState>", "[PersistentState] public bool Forbidden"),
    B(
      "Interactive pages are **prerendered** first (HTML is sent immediately), then the circuit starts and the component initializes again. Without help, the recipe would be loaded from the database twice.",
      "`[PersistentState]` serializes the property into the prerendered HTML and restores it when the component becomes interactive, so `OnInitializedAsync` finds `Input` already set and skips the query.",
      "The user is read from the cascading `Task<AuthenticationState>`, which is the pattern the analyzer recommends.",
    ),
    NEW(".NET 10", "Declarative persistent component state with `[PersistentState]`."),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Edit.razor", "@foreach (var ingredient in Input.Ingredients)", "<button type=\"button\" class=\"btn btn-sm btn-outline-dark\""),
    P("Each ingredient row binds to an `IngredientInput` object. `@key` keeps the DOM rows stable when rows are removed, and each row has its own `<ValidationMessage>`, which works because of `[ValidatableType]` (section 9.1)."),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Edit.razor", "private async Task SaveAsync()", "            };"),
    B(
      "Free-text fields (one step per line, comma-separated tags) are folded back into the model, then the whole form is validated with `await editContext.ValidateAsync()`.",
      "The result is a `SaveOutcome` union. The `switch` expression maps every case to either a navigation or an error message, again with no default arm.",
    ),
    NEW(".NET 11", "`EditContext.ValidateAsync()`; the synchronous `Validate()` is now marked obsolete."),

    H2("10.6 Live activity — RendererInfo and async streams"),
    ex("src/RecipeBox.Web/Components/Pages/LiveActivity.razor", "protected override void OnInitialized()", "catch (OperationCanceledException) { }"),
    B(
      "`RendererInfo.IsInteractive` is false during the static prerender pass and true once the circuit is live. The page subscribes to the feed only when it is actually interactive.",
      "`await foreach` consumes the feed's `IAsyncEnumerable`; `InvokeAsync(StateHasChanged)` marshals the re-render back onto the component's synchronization context.",
      "The page is named `LiveActivity` because a component named `Activity` would clash with `System.Diagnostics.Activity` in the template's Error page.",
    ),
    NEW(".NET 9", "`RendererInfo` (and `AssignedRenderMode`) to detect where and how a component is currently rendering."),

    H2("10.7 RecipeCard — a reusable component"),
    ex("src/RecipeBox.Web/Components/Shared/RecipeCard.razor", "<a class=\"recipe-card\"", "=}"),
    P("`[EditorRequired]` together with `required` makes the `Recipe` parameter mandatory at compile time. The card uses the C# 14 extension property `TotalMinutes.AsDuration` directly in markup."),

    H2("10.8 Trash — static SSR form handling"),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Trash.razor", "<form method=\"post\"", "</form>"),
    ex("src/RecipeBox.Web/Components/Pages/Recipes/Trash.razor", "private async Task RestoreAsync(int id)", "items = await Recipes.GetTrashAsync"),
    B(
      "This page is **not** interactive: it has no render mode and no SignalR circuit. Each Restore button is an ordinary HTML form POST.",
      "`@formname` gives each form a unique name (`restore-12`). Blazor writes it into a hidden `_handler` field, and on POST it runs that form's `@onsubmit` handler after `OnInitializedAsync` has loaded the list.",
      "`<AntiforgeryToken />` adds the hidden token that `UseAntiforgery()` checks, and `data-enhance` lets enhanced navigation patch the result into the page without a full reload.",
      "The restore result is a `SaveOutcome` union. The tuple-returning `switch` turns every case into a message, again with no default arm.",
      "Deleting from the editor now lands here, so a soft delete is always visibly undoable. `GetTrashAsync` switches off only the `SoftDelete` named filter (section 9.2).",
    ),
    NEW(".NET 8", "Form handling in static server rendering: `@formname`, `@onsubmit` and `[SupplyParameterFromForm]` work without an interactive circuit."),

    // ------------------------------------------------------------------------------------------
    H1("11. Identity and passkeys"),
    P("The account pages under `Components/Account/` come unmodified from the .NET 11 Blazor template (`dotnet new blazor --auth Individual --use-local-db`). They provide registration, login, two-factor authentication, external logins and **passkeys**."),
    B(
      "A passkey is a WebAuthn credential (Windows Hello, Touch ID, a phone or a security key). The private key never leaves the user's device, so there is no password to phish or leak.",
      "Sign in, open *Account › Passkeys*, and register one. The login page then offers a passkey sign-in button.",
      "Passkeys are stored in the `AspNetUserPasskeys` table created by Identity schema version 3 (section 5.5). Its credential data is itself a `json` column.",
      "Demo account: `demo@recipebox.local` / `Demo!Passw0rd`.",
    ),

    // ------------------------------------------------------------------------------------------
    H1("12. Tests"),
    P("The test project uses xunit v3 on Microsoft.Testing.Platform. Unit tests cover the embedding generator and formatting helpers. Integration tests boot the **real app in memory** with `WebApplicationFactory` against a **throwaway LocalDB database**, because vector and JSON features cannot be faked with an in-memory provider."),

    H2("12.1 The test host"),
    ex("tests/RecipeBox.Tests/RecipeBoxAppFactory.cs", "protected override void ConfigureWebHost", "=        });"),
    B(
      "Each fixture gets a unique database name (`RecipeBox_Tests_<guid>`), and `DisposeAsync` drops it with `EnsureDeletedAsync`.",
      "A header-based test authentication scheme replaces cookies: a request carrying `X-Test-User: <id>` is treated as signed in as that user. The default authorization policy accepts either scheme.",
    ),
    ex("tests/RecipeBox.Tests/RecipeBoxAppFactory.cs", "protected override Task<AuthenticateResult> HandleAuthenticateAsync", "return Task.FromResult(AuthenticateResult.Success"),

    H2("12.2 Example tests"),
    ex("tests/RecipeBox.Tests/RecipeApiTests.cs", "public async Task Semantic_search_ranks", "Assert.Equal(hits.OrderByDescending"),
    P("This proves the full vector pipeline end to end: HTTP → endpoint → service → embedding → SQL Server `VECTOR_DISTANCE` → ranked JSON."),
    ex("tests/RecipeBox.Tests/RecipeApiTests.cs", "var viewer = Task.Run", "using var reader = new StreamReader"),
    P("The in-memory test server returns SSE response headers only when the first event is written, so views are generated **before** connecting. Otherwise the test would wait forever for headers that need an event that has not been triggered yet."),
    ex("tests/RecipeBox.Tests/EmbeddingTests.cs", "public void Plurals_and_shared_words", "Assert.True(Cosine(query, related)"),
    P("`TestContext.Current.CancellationToken` (xunit v3) is passed to every async call in the tests so a cancelled test run stops promptly."),

    // ------------------------------------------------------------------------------------------
    H1("13. Index of new features used"),
    P("Each feature below is used in the running application. Version is the release that introduced it."),
    { type: "table", head: ["Feature", "Introduced in", "Where it's used"], widths: [3400, 1800, 4160], rows: [
      ["Union types", "C# 15", "Domain/Outcomes.cs; switches in RecipeEndpoints and Edit.razor"],
      ["Collection-expression arguments `[with(...)]`", "C# 15", "Search/HashingEmbeddingGenerator.cs"],
      ["Extension members (extension properties)", "C# 14", "Domain/RecipeExtensions.cs; ClaimsPrincipal.UserId"],
      ["`field` keyword", "C# 14", "Domain/Recipe.cs (Title, Summary, Cuisine)"],
      ["`System.Threading.Lock` + lock statement", ".NET 9 / C# 13", "Recipes/ActivityFeed.cs"],
      ["Primary constructors, collection expressions", "C# 12", "Throughout"],
      ["`EditContext.ValidateAsync`", ".NET 11", "Edit.razor"],
      ["OpenAPI 3.2 output", "ASP.NET Core 11", "/openapi/v1.json"],
      ["Built-in Minimal API validation (`AddValidation`)", ".NET 10", "Program.cs; POST/PUT /api/recipes"],
      ["`[ValidatableType]` nested validation", ".NET 10", "Recipes/Contracts.cs; Edit.razor"],
      ["`TypedResults.ServerSentEvents`", ".NET 10", "GET /api/activity"],
      ["`NavigationManager.NotFound()` + `NotFoundPage`", ".NET 10", "Routes.razor; Details.razor; Edit.razor"],
      ["`[PersistentState]`", ".NET 10", "Edit.razor"],
      ["Passkeys in Identity (schema v3)", ".NET 10", "Program.cs; Components/Account"],
      ["API-aware cookie auth (401/403, no redirect)", ".NET 10", "All /api write endpoints"],
      ["LINQ `LeftJoin`", ".NET 10 / EF Core 10", "RecipeService.GetAsync"],
      ["Complex collections mapped to JSON", "EF Core 10", "ApplicationDbContext (Ingredients)"],
      ["Named query filters", "EF Core 10", "SoftDelete filter; Trash page and API"],
      ["`ExecuteUpdateAsync` with statement lambda", "EF Core 10", "RecipeService.RecordViewAsync"],
      ["`VectorDistance` / `SqlVector<float>`", "EF Core 10", "Search and similar recipes"],
      ["Native `vector` type + `VECTOR_DISTANCE`", "SQL Server 2025", "Recipes.Embedding"],
      ["Native `json` type", "SQL Server 2025", "Ingredients, Steps, Tags, passkey data"],
      ["`dotnet test` on Microsoft.Testing.Platform", ".NET 10 SDK", "global.json; test project"],
      ["HybridCache", ".NET 9", "Stats and similar-recipes caching"],
      ["Built-in OpenAPI generation", ".NET 9", "Program.cs; /openapi/v1.json"],
      ["`MapStaticAssets`", ".NET 9", "Program.cs"],
      ["`RendererInfo`", ".NET 9", "LiveActivity.razor"],
      ["`.slnx` solution format", ".NET 9 SDK", "RecipeBox.slnx"],
      ["Aspire AppHost with `AddDotnetProject`", "Aspire 17", "src/RecipeBox.AppHost"],
      ["`IEmbeddingGenerator` abstraction", "Microsoft.Extensions.AI", "Search/HashingEmbeddingGenerator.cs"],
      ["Blazor Web App model (static SSR, streaming, enhanced nav)", ".NET 8", "Home.razor; Recipes/Index.razor"],
      ["Static SSR form handling (`@formname`, `@onsubmit`)", ".NET 8", "Recipes/Trash.razor"],
      ["`TimeProvider`", ".NET 8", "RecipeService"],
    ]},

    // ------------------------------------------------------------------------------------------
    H1("14. Running and regenerating"),
    { type: "code", file: "(commands)", caption: "Common commands (run in the RecipeBox folder)", code:
`dotnet tool restore                                               # local dotnet-ef
dotnet build                                                      # expect 0 warnings
dotnet test                                                       # 30 tests, real LocalDB
dotnet run --project src/RecipeBox.Web --launch-profile http      # http://localhost:5027
dotnet run --project src/RecipeBox.AppHost --launch-profile http  # app + Aspire dashboard

# Regenerate this guide (.docx and .txt; .pdf via Microsoft Word):
cd docs/_build && npm install && node build-docs.mjs` },
    P("This document is generated from `docs/_build/content.mjs`, and every code block is read from the source at build time. When the code changes, rerun the build. If an excerpt's anchor text no longer exists, the build stops and names it, so the guide cannot silently go stale."),
  ];
}
