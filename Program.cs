using KubernetesProbesDotnet.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient();

builder.Services.AddHealthChecks()
    // --- LIVENESS: only checks the process itself ---
    .AddCheck<SelfHealthCheck>(
        name: "self",
        tags: ["live"])

    // --- LIVENESS + READINESS: disk affects both ---
    .AddCheck<DiskSpaceHealthCheck>(
        name: "disk-space",
        tags: ["live", "ready"])

    // --- READINESS: SQL Server (required to serve requests) ---
    // Uncomment and configure the connection string via appsettings or environment variable.
    // .AddSqlServer(
    //     connectionString: builder.Configuration.GetConnectionString("SqlServer")!,
    //     name: "sql-server",
    //     failureStatus: HealthStatus.Unhealthy,
    //     tags: ["ready"])

    // --- READINESS: Redis (degraded, not unhealthy — cache miss is survivable) ---
    // .AddRedis(
    //     redisConnectionString: builder.Configuration.GetConnectionString("Redis")!,
    //     name: "redis",
    //     failureStatus: HealthStatus.Degraded,
    //     tags: ["ready"])

    // --- STARTUP: signals that initialisation is complete ---
    .AddCheck<StartupHealthCheck>(
        name: "startup-complete",
        tags: ["startup"]);

var app = builder.Build();

// ── Startup sequence ─────────────────────────────────────────────────────────
// Simulate migrations, cache warm-up, connection pool establishment, etc.
// In a real app, replace this with:
//
//   using var scope = app.Services.CreateScope();
//   var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
//   await db.Database.MigrateAsync();
//
await Task.Delay(500); // simulates startup work
StartupHealthCheck.MarkStartupComplete();

// ── Probe endpoints ───────────────────────────────────────────────────────────

// Kubernetes liveness probe → /health/live
// Question: is the process alive and worth keeping?
// Failure action: container restart.
// Only fails when restart would fix the problem (e.g. memory leak, deadlock).
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live"),
    ResultStatusCodes =
    {
        [HealthStatus.Healthy]   = StatusCodes.Status200OK,
        [HealthStatus.Degraded]  = StatusCodes.Status200OK,  // degraded = still alive, don't restart
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
});

// Kubernetes readiness probe → /health/ready
// Question: can this pod serve traffic right now?
// Failure action: pod removed from Service load balancer, container keeps running.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResultStatusCodes =
    {
        [HealthStatus.Healthy]   = StatusCodes.Status200OK,
        [HealthStatus.Degraded]  = StatusCodes.Status200OK,  // degraded can still serve requests
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
});

// Kubernetes startup probe → /health/startup
// Question: has initialisation finished?
// While failing, liveness and readiness probes are suspended by Kubernetes.
app.MapHealthChecks("/health/startup", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("startup"),
    ResultStatusCodes =
    {
        [HealthStatus.Healthy]   = StatusCodes.Status200OK,
        [HealthStatus.Degraded]  = StatusCodes.Status503ServiceUnavailable,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
});

app.MapGet("/", () => "Kubernetes Probes + .NET demo. Try /health/live, /health/ready, /health/startup");

app.Run();
