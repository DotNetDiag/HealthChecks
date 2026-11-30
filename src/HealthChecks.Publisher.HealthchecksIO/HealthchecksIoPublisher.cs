using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace HealthChecks.Publisher.HealthchecksIO;

internal sealed class HealthchecksIoPublisher : IHealthCheckPublisher
{
    internal const string HTTP_CLIENT_NAME = "HealthChecks.Publisher.HealthchecksIO";

    private static readonly Action<ILogger, string, string, Exception?> _logPingFailure =
        LoggerMessage.Define<string, string>(
            LogLevel.Warning,
            new EventId(1, "HealthchecksIoPingFailed"),
            "Healthchecks.io ping for {Destination} was not confirmed. {Reason}");

    private readonly IHttpClientFactory _clientFactory;
    private readonly ILogger<HealthchecksIoPublisher> _logger;
    private readonly Uri _pingUrl;
    private readonly Uri _failureUrl;
    private readonly string _name;
    private readonly HashSet<string> _healthCheckNames;
    private readonly bool _treatDegradedAsFailure;

    public HealthchecksIoPublisher(
        IHttpClientFactory clientFactory,
        ILogger<HealthchecksIoPublisher> logger,
        Uri pingUrl,
        string name,
        HashSet<string> healthCheckNames,
        bool treatDegradedAsFailure)
    {
        _clientFactory = clientFactory;
        _logger = logger;
        _pingUrl = pingUrl;
        _failureUrl = new UriBuilder(pingUrl) { Path = pingUrl.AbsolutePath.TrimEnd('/') + "/fail" }.Uri;
        _name = name;
        _healthCheckNames = healthCheckNames;
        _treatDegradedAsFailure = treatDegradedAsFailure;
    }

    public async Task PublishAsync(HealthReport report, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (report.Entries.Count == 0 || !_healthCheckNames.IsSubsetOf(report.Entries.Keys))
        {
            return;
        }

        var status = _healthCheckNames.Count == 0
            ? report.Status
            : report.Entries.Where(entry => _healthCheckNames.Contains(entry.Key)).Min(entry => entry.Value.Status);
        bool isFailure = status == HealthStatus.Unhealthy || (status == HealthStatus.Degraded && _treatDegradedAsFailure);

        using var client = _clientFactory.CreateClient(HTTP_CLIENT_NAME);
        try
        {
            using var response = await client.PostAsync(isFailure ? _failureUrl : _pingUrl, content: null, cancellationToken)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                LogPingFailure(FormattableString.Invariant($"The endpoint returned HTTP {(int)response.StatusCode}."));
                return;
            }

            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!string.Equals(body.Trim(), "OK", StringComparison.Ordinal))
            {
                LogPingFailure("The response did not acknowledge the ping.");
            }
        }
        catch (HttpRequestException)
        {
            LogPingFailure("The HTTP request failed.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogPingFailure("The HTTP request timed out.");
        }
    }

    private void LogPingFailure(string reason) => _logPingFailure(_logger, _name, reason, null);
}
