using Couchbase;
using Couchbase.Diagnostics;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthChecks.Couchbase;

/// <summary>
/// Checks the availability of selected Couchbase services.
/// </summary>
public sealed class CouchbaseHealthCheck : IHealthCheck
{
    private readonly ICluster _cluster;
    private readonly string? _bucketName;
    private readonly ServiceType[] _serviceTypes;

    public CouchbaseHealthCheck(ICluster cluster, CouchbaseHealthCheckOptions? options = null)
    {
        _cluster = Guard.ThrowIfNull(cluster);
        options ??= new CouchbaseHealthCheckOptions();

        if (options.BucketName is not null && string.IsNullOrWhiteSpace(options.BucketName))
            throw new ArgumentException("A bucket name must contain a non-whitespace character.", nameof(options));

        _bucketName = options.BucketName;
        _serviceTypes = options.ServiceTypes.Distinct().ToArray();

        if (_serviceTypes.Length == 0)
            throw new ArgumentException("At least one Couchbase service must be selected.", nameof(options));
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var options = new PingOptions()
                .ServiceTypes(_serviceTypes)
                .CancellationToken(cancellationToken);

            IPingReport report;
            if (_bucketName is null)
            {
                report = await _cluster.PingAsync(options).WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var bucket = await _cluster.BucketAsync(_bucketName).AsTask().WaitAsync(cancellationToken).ConfigureAwait(false);
                report = await bucket.PingAsync(options).WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            var respondingServices = report.Services.Values
                .SelectMany(endpoints => endpoints)
                .Where(endpoint => endpoint.State == ServiceState.Ok)
                .Select(endpoint => endpoint.Type)
                .ToHashSet();

            var unavailableServices = _serviceTypes.Where(service => !respondingServices.Contains(service)).ToArray();

            return unavailableServices.Length == 0
                ? HealthCheckResult.Healthy()
                : new HealthCheckResult(
                    context.Registration.FailureStatus,
                    $"No Couchbase endpoint responded for: {string.Join(", ", unavailableServices)}.");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, exception: ex);
        }
    }
}
