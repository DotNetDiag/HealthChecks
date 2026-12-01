using Hazelcast;
using NSubstitute;

namespace HealthChecks.Hazelcast.Tests;

public sealed class HazelcastConformanceTests : ConformanceTests<IHazelcastClient, HazelcastHealthCheck, HazelcastHealthCheckOptions>
{
    protected override IHazelcastClient CreateClientForNonExistingEndpoint() => Substitute.For<IHazelcastClient>();

    protected override HazelcastHealthCheckOptions CreateHealthCheckOptions() => new();

    protected override HazelcastHealthCheck CreateHealthCheck(IHazelcastClient client, HazelcastHealthCheckOptions? options) =>
        new(client, options);

    protected override IHealthChecksBuilder AddHealthCheck(
        IHealthChecksBuilder builder,
        Func<IServiceProvider, IHazelcastClient>? clientFactory = default,
        Func<IServiceProvider, HazelcastHealthCheckOptions>? optionsFactory = default,
        string? healthCheckName = default,
        HealthStatus? failureStatus = default,
        IEnumerable<string>? tags = default,
        TimeSpan? timeout = default) =>
        builder.AddHazelcast(clientFactory, optionsFactory, healthCheckName, failureStatus, tags, timeout);
}
