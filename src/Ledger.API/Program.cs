using System.Reflection;
using Ledger.API.Common;
using Ledger.API.Extensions;
using Ledger.Application.Extensions;
using Ledger.Infrastructure.Extensions;
using Ledger.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.SetupConfiguration();

builder.AddLogging();
builder.Services.AddObservability();

builder.Services.AddCorsPolicy();

builder.Services.AddAuthentication(configuration);

builder.Services.AddApplication(Assembly.Load("Ledger.Application"));

builder.Services.AddInfrastructure(configuration, builder.Environment, Assembly.Load("Ledger.Infrastructure"));

builder.Services.AddEndpoints();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<LedgerDbContext>(tags: ["ready"]);
builder.Services.AddOpenApi();

var app = builder.Build();

var logger = app.Services.GetRequiredService<ILogger<Program>>();

app.UseCors("Development");

app.RegisterMinimalEndpoints();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Ledger.API V1")
            .WithTheme(ScalarTheme.Purple)
            .HideDarkModeToggle()
            .WithDefaultHttpClient(ScalarTarget.JavaScript, ScalarClient.Axios);
    });
}

if (app.Environment.IsProduction())
{
    app.Services.ApplyPendingMigrations();
}

try
{
    logger.LogInformation("Ledger.API is starting up");
    app.Run();
}
catch (Exception ex)
{
    logger.LogCritical(ex, "Application start-up failed");
    throw;
}

// Required for integration tests
public partial class Program;
