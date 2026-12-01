using Couchbase;
using HealthChecks.Couchbase;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers Couchbase health checks.
/// </summary>
public static class CouchbaseHealthCheckBuilderExtensions
{
    private const string NAME = "couchbase";

    /// <summary>
    /// Adds a health check for Couchbase.
    /// </summary>
    /// <param name="builder">The health checks builder.</param>
    /// <param name="clusterFactory">An optional factory for an application-owned cluster. By default, the cluster is resolved from DI.</param>
    /// <param name="optionsFactory">An optional factory for the bucket and services to check.</param>
    /// <param name="name">The health check name. Defaults to <c>couchbase</c>.</param>
    /// <param name="failureStatus">The status to report on failure. Defaults to <see cref="HealthStatus.Unhealthy"/>.</param>
    /// <param name="tags">Tags for selecting this check.</param>
    /// <param name="timeout">An optional health check timeout.</param>
    public static IHealthChecksBuilder AddCouchbase(
        this IHealthChecksBuilder builder,
        Func<IServiceProvider, ICluster>? clusterFactory = null,
        Func<IServiceProvider, CouchbaseHealthCheckOptions>? optionsFactory = null,
        string? name = null,
        HealthStatus? failureStatus = null,
        IEnumerable<string>? tags = null,
        TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.Add(new HealthCheckRegistration(
            name ?? NAME,
            services => new CouchbaseHealthCheck(
                clusterFactory?.Invoke(services) ?? services.GetRequiredService<ICluster>(),
                optionsFactory?.Invoke(services)),
            failureStatus,
            tags,
            timeout));
    }
}
