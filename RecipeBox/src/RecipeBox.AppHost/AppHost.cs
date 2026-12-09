// Aspire AppHost: one command starts the web app *and* the Aspire dashboard
// (structured logs, distributed traces incl. SQL commands, metrics, health).
var builder = DistributedApplication.CreateBuilder(args);

// SQL Server 2025 LocalDB runs on the host — no Docker required. The connection string
// lives in this project's appsettings.json under ConnectionStrings:recipebox and is
// injected into the web app as ConnectionStrings__recipebox.
var database = builder.AddConnectionString("recipebox");

// Aspire 17: projects are added by path (AddDotnetProject) instead of the generated Projects.* types.
builder.AddDotnetProject("web", "../RecipeBox.Web/RecipeBox.Web.csproj")
    .WithReference(database)
    .WithExternalHttpEndpoints();

builder.Build().Run();
