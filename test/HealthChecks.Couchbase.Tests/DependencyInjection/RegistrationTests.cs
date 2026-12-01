using Couchbase;
using NSubstitute;

namespace HealthChecks.Couchbase.Tests.DependencyInjection;

public class couchbase_registration_should
{
    [Fact]
    public void resolve_the_shared_cluster_from_services()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<ICluster>());
        services.AddHealthChecks().AddCouchbase();

        using var serviceProvider = services.BuildServiceProvider();
        var registration = serviceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations.Single();

        registration.Name.ShouldBe("couchbase");
        registration.Factory(serviceProvider).ShouldBeOfType<CouchbaseHealthCheck>();
    }

    [Fact]
    public void use_the_factories_and_registration_settings()
    {
        var services = new ServiceCollection();
        var cluster = Substitute.For<ICluster>();
        var clusterFactoryCalled = false;
        var optionsFactoryCalled = false;
        var timeout = TimeSpan.FromSeconds(3);

        services.AddHealthChecks()
            .AddCouchbase(
                clusterFactory: _ =>
                {
                    clusterFactoryCalled = true;
                    return cluster;
                },
                optionsFactory: _ =>
                {
                    optionsFactoryCalled = true;
                    return new CouchbaseHealthCheckOptions { BucketName = "orders" };
                },
                name: "orders",
                failureStatus: HealthStatus.Degraded,
                tags: ["ready"],
                timeout: timeout);

        using var serviceProvider = services.BuildServiceProvider();
        var registration = serviceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations.Single();

        registration.Factory(serviceProvider).ShouldBeOfType<CouchbaseHealthCheck>();
        clusterFactoryCalled.ShouldBeTrue();
        optionsFactoryCalled.ShouldBeTrue();
        registration.Name.ShouldBe("orders");
        registration.FailureStatus.ShouldBe(HealthStatus.Degraded);
        registration.Tags.ShouldBe(["ready"]);
        registration.Timeout.ShouldBe(timeout);
    }
}
