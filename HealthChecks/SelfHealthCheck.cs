using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KubernetesProbesDotnet.HealthChecks;

/// <summary>
/// Liveness check: verifies the process itself is healthy.
/// Only fails when a restart would actually fix the problem (e.g. memory leak).
/// Does NOT check external dependencies — that's the readiness probe's job.
/// </summary>
public class SelfHealthCheck : IHealthCheck
{
    private const long MemoryLimitMb = 2048;

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var allocatedMemoryMb = GC.GetTotalMemory(forceFullCollection: false) / 1_048_576;

        if (allocatedMemoryMb > MemoryLimitMb)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                $"Memory usage critical: {allocatedMemoryMb} MB allocated. Possible memory leak.",
                data: new Dictionary<string, object> { ["allocated_mb"] = allocatedMemoryMb }));
        }

        return Task.FromResult(HealthCheckResult.Healthy(
            data: new Dictionary<string, object> { ["allocated_mb"] = allocatedMemoryMb }));
    }
}
