using Couchbase;
using Couchbase.Diagnostics;
using NSubstitute;

namespace HealthChecks.Couchbase.Tests;

public class CouchbaseConformanceTests : ConformanceTests<ICluster, CouchbaseHealthCheck, CouchbaseHealthCheckOptions>
{
    protected override IHealthChecksBuilder AddHealthCheck(
        IHealthChecksBuilder builder,
        Func<IServiceProvider, ICluster>? clientFactory = default,
        Func<IServiceProvider, CouchbaseHealthCheckOptions>? optionsFactory = default,
        string? healthCheckName = default,
        HealthStatus? failureStatus = default,
        IEnumerable<string>? tags = default,
        TimeSpan? timeout = default)
    {
        return builder.AddCouchbase(clientFactory, optionsFactory, healthCheckName, failureStatus, tags, timeout);
    }

    protected override ICluster CreateClientForNonExistingEndpoint()
    {
        var cluster = Substitute.For<ICluster>();
        cluster.PingAsync(Arg.Any<PingOptions>())
            .Returns(Task.FromException<IPingReport>(new InvalidOperationException("Couchbase is unavailable.")));
        return cluster;
    }

    protected override CouchbaseHealthCheck CreateHealthCheck(ICluster client, CouchbaseHealthCheckOptions? options)
    {
        return new CouchbaseHealthCheck(client, options);
    }

    protected override CouchbaseHealthCheckOptions CreateHealthCheckOptions()
    {
        return new CouchbaseHealthCheckOptions();
    }
}
