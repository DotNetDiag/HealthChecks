using Couchbase;
using Testcontainers.Couchbase;

namespace HealthChecks.Couchbase.Tests.Functional;

public class couchbase_healthcheck_functional_should(CouchbaseContainerFixture fixture) : IClassFixture<CouchbaseContainerFixture>
{
    [Fact]
    public async Task verify_a_live_cluster_and_bucket()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var cluster = await ConnectAsync(cancellationToken);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(cluster);
        services.AddHealthChecks()
            .AddCouchbase(timeout: TimeSpan.FromSeconds(15))
            .AddCouchbase(
                optionsFactory: _ => new CouchbaseHealthCheckOptions { BucketName = fixture.BucketName },
                name: "bucket",
                timeout: TimeSpan.FromSeconds(15));

        await using var serviceProvider = services.BuildServiceProvider();
        var healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);

        report.Entries["couchbase"].Status.ShouldBe(HealthStatus.Healthy);
        report.Entries["bucket"].Status.ShouldBe(HealthStatus.Healthy);
    }

    [Fact]
    public async Task report_a_missing_bucket_as_unhealthy()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var cluster = await ConnectAsync(cancellationToken);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(cluster);
        services.AddHealthChecks()
            .AddCouchbase(
                optionsFactory: _ => new CouchbaseHealthCheckOptions { BucketName = "missing-bucket" },
                timeout: TimeSpan.FromSeconds(15));

        await using var serviceProvider = services.BuildServiceProvider();
        var healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);

        report.Entries["couchbase"].Status.ShouldBe(HealthStatus.Unhealthy);
    }

    private Task<ICluster> ConnectAsync(CancellationToken cancellationToken) =>
        Cluster.ConnectAsync(fixture.ConnectionString, CouchbaseBuilder.DefaultUsername, CouchbaseBuilder.DefaultPassword)
            .WaitAsync(cancellationToken);
}
