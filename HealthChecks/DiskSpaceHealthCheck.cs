using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KubernetesProbesDotnet.HealthChecks;

/// <summary>
/// Checks available disk space on the root drive.
/// Used in both liveness and readiness probes — a full disk affects both.
/// Degraded: below 2× threshold. Unhealthy: below threshold.
/// </summary>
public class DiskSpaceHealthCheck : IHealthCheck
{
    private readonly long _unhealthyThresholdBytes;
    private readonly long _degradedThresholdBytes;

    public DiskSpaceHealthCheck(long minimumFreeMegabytes = 500)
    {
        _unhealthyThresholdBytes = minimumFreeMegabytes * 1024 * 1024;
        _degradedThresholdBytes = _unhealthyThresholdBytes * 2;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var drive = DriveInfo.GetDrives()
            .FirstOrDefault(d => d.IsReady && d.Name == "/");

        if (drive is null)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Root drive not found."));
        }

        var freeBytes = drive.AvailableFreeSpace;
        var freeMb = freeBytes / (1024 * 1024);
        var totalMb = drive.TotalSize / (1024 * 1024);

        var data = new Dictionary<string, object>
        {
            ["free_mb"] = freeMb,
            ["total_mb"] = totalMb
        };

        if (freeBytes < _unhealthyThresholdBytes)
        {
            return Task.FromResult(
                HealthCheckResult.Unhealthy($"Low disk space: {freeMb} MB free.", data: data));
        }

        if (freeBytes < _degradedThresholdBytes)
        {
            return Task.FromResult(
                HealthCheckResult.Degraded($"Disk space getting low: {freeMb} MB free.", data: data));
        }

        return Task.FromResult(HealthCheckResult.Healthy(data: data));
    }
}
