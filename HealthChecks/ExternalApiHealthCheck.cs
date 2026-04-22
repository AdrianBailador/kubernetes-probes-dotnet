using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KubernetesProbesDotnet.HealthChecks;

/// <summary>
/// Checks connectivity to an external HTTP dependency.
/// Uses an explicit 3-second timeout — always shorter than the probe's timeoutSeconds.
/// Returns Degraded (not Unhealthy) because external API downtime doesn't require a pod restart.
/// </summary>
public class ExternalApiHealthCheck : IHealthCheck
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _url;
    private readonly string _name;

    public ExternalApiHealthCheck(IHttpClientFactory httpClientFactory, string url, string name)
    {
        _httpClientFactory = httpClientFactory;
        _url = url;
        _name = name;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(3)); // never wait more than 3 seconds

        try
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.GetAsync(_url, cts.Token);

            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy($"{_name} is reachable.")
                : HealthCheckResult.Degraded(
                    $"{_name} returned {(int)response.StatusCode}.",
                    data: new Dictionary<string, object> { ["status_code"] = (int)response.StatusCode });
        }
        catch (OperationCanceledException)
        {
            return HealthCheckResult.Degraded($"{_name} timed out after 3 seconds.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded($"{_name} is unreachable.", ex);
        }
    }
}
