using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using RecipeBox.Web.Components;
using RecipeBox.Web.Components.Account;
using RecipeBox.Web.Data;
using RecipeBox.Web.Recipes;
using RecipeBox.Web.Search;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: OpenTelemetry, health checks, resilience, service discovery.
builder.AddServiceDefaults();

// ---- Blazor ------------------------------------------------------------------------------------
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---- Identity (cookie auth + passkeys/WebAuthn, schema v3) -------------------------------------
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();
builder.Services.AddAuthorization();

// ---- EF Core 11 on SQL Server 2025 -------------------------------------------------------------
// "recipebox" is supplied by the Aspire AppHost (ConnectionStrings__recipebox) or appsettings.json.
var connectionString = builder.Configuration.GetConnectionString("recipebox")
    ?? throw new InvalidOperationException("Connection string 'recipebox' not found.");

// A factory for Blazor circuits and services; it also registers ApplicationDbContext as scoped for Identity.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql
        // Level 170 = SQL Server 2025: lets EF use the native `json` type and other 2025 features.
        .UseCompatibilityLevel(170)
        .EnableRetryOnFailure()));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;   // includes passkey storage
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

// ---- App services ------------------------------------------------------------------------------
builder.Services.AddHybridCache();                // L1 in-memory, plus L2 when an IDistributedCache is registered
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ActivityFeed>();
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>, HashingEmbeddingGenerator>();
builder.Services.AddScoped<RecipeService>();

// ---- Minimal API plumbing ----------------------------------------------------------------------
builder.Services.AddValidation();                 // source-generated DataAnnotations validation for endpoints + Blazor
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Info.Title = "RecipeBox API";
        doc.Info.Description = "ASP.NET Core 11 Minimal API backed by EF Core 11 and SQL Server 2025 vectors.";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

await DatabaseInitializer.InitializeAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
// Pages get the Blazor "Not Found" page; API calls get RFC 9457 problem+json bodies instead
// (re-executing a PUT/DELETE against a page would otherwise turn a 403/404 into a 405).
static bool IsApi(HttpContext ctx) => ctx.Request.Path.StartsWithSegments("/api");
app.UseWhen(IsApi, api => api.UseStatusCodePages());
app.UseWhen(ctx => !IsApi(ctx), pages => pages.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();

app.MapOpenApi();                                  // /openapi/v1.json (OpenAPI 3.2 by default in ASP.NET Core 11)
app.MapScalarApiReference();                       // /scalar — interactive API explorer
app.MapRecipeApi();
app.MapDefaultEndpoints();                         // /health, /alive

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

app.Run();

/// <summary>Exposed for WebApplicationFactory in the integration tests.</summary>
public partial class Program;
