using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KubernetesProbesDotnet.HealthChecks;

/// <summary>
/// Startup check: signals when the application has finished its initialisation sequence.
/// While this check fails, Kubernetes suspends liveness and readiness probes.
/// Call MarkStartupComplete() from Program.cs after migrations, cache warm-up, etc.
/// </summary>
public class StartupHealthCheck : IHealthCheck
{
    private static volatile bool _startupComplete = false;

    public static void MarkStartupComplete() => _startupComplete = true;

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_startupComplete)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                "Application has not completed startup sequence yet."));
        }

        return Task.FromResult(HealthCheckResult.Healthy("Startup complete."));
    }
}
