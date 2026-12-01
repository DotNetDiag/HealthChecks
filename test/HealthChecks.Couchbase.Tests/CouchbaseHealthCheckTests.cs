using Couchbase;
using Couchbase.Diagnostics;
using NSubstitute;

namespace HealthChecks.Couchbase.Tests;

public class couchbase_healthcheck_should
{
    [Fact]
    public void reject_a_blank_bucket_name()
    {
        var cluster = Substitute.For<ICluster>();
        var options = new CouchbaseHealthCheckOptions { BucketName = " " };

        Should.Throw<ArgumentException>(() => new CouchbaseHealthCheck(cluster, options))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public void require_at_least_one_service()
    {
        var cluster = Substitute.For<ICluster>();
        var options = new CouchbaseHealthCheckOptions();
        options.ServiceTypes.Clear();

        Should.Throw<ArgumentException>(() => new CouchbaseHealthCheck(cluster, options))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public async Task be_healthy_if_each_required_service_responds()
    {
        var cluster = Substitute.For<ICluster>();
        var report = CreateReport(
            CreateEndpoint(ServiceType.KeyValue, ServiceState.Timeout),
            CreateEndpoint(ServiceType.KeyValue, ServiceState.Ok),
            CreateEndpoint(ServiceType.Query, ServiceState.Ok));
        cluster.PingAsync(Arg.Any<PingOptions>()).Returns(Task.FromResult(report));
        var options = new CouchbaseHealthCheckOptions { ServiceTypes = { ServiceType.Query } };

        var result = await new CouchbaseHealthCheck(cluster, options)
            .CheckHealthAsync(CreateContext(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(HealthStatus.Healthy);
    }

    [Fact]
    public async Task report_configured_failure_if_a_service_is_missing_or_fails()
    {
        var cluster = Substitute.For<ICluster>();
        var report = CreateReport(
            CreateEndpoint(ServiceType.KeyValue, ServiceState.Timeout),
            CreateEndpoint(ServiceType.Query, ServiceState.Ok));
        cluster.PingAsync(Arg.Any<PingOptions>()).Returns(Task.FromResult(report));
        var options = new CouchbaseHealthCheckOptions { ServiceTypes = { ServiceType.Query, ServiceType.Search } };

        var result = await new CouchbaseHealthCheck(cluster, options)
            .CheckHealthAsync(CreateContext(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Description.ShouldBe("No Couchbase endpoint responded for: KeyValue, Search.");
    }

    [Fact]
    public async Task ping_the_configured_bucket()
    {
        var cluster = Substitute.For<ICluster>();
        var bucket = Substitute.For<IBucket>();
        cluster.BucketAsync("orders").Returns(ValueTask.FromResult(bucket));
        var report = CreateReport(CreateEndpoint(ServiceType.KeyValue, ServiceState.Ok));
        bucket.PingAsync(Arg.Any<PingOptions>()).Returns(Task.FromResult(report));
        var options = new CouchbaseHealthCheckOptions { BucketName = "orders" };

        var result = await new CouchbaseHealthCheck(cluster, options)
            .CheckHealthAsync(CreateContext(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(HealthStatus.Healthy);
        await cluster.Received(1).BucketAsync("orders");
        await bucket.Received(1).PingAsync(Arg.Any<PingOptions>());
    }

    [Fact]
    public async Task report_configured_failure_when_the_sdk_throws()
    {
        var cluster = Substitute.For<ICluster>();
        var exception = new InvalidOperationException("SDK ping failed.");
        cluster.PingAsync(Arg.Any<PingOptions>()).Returns(Task.FromException<IPingReport>(exception));

        var result = await new CouchbaseHealthCheck(cluster)
            .CheckHealthAsync(CreateContext(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Exception.ShouldBeSameAs(exception);
    }

    [Fact]
    public async Task cancel_an_in_progress_sdk_call()
    {
        var cluster = Substitute.For<ICluster>();
        var pendingPing = new TaskCompletionSource<IPingReport>(TaskCreationOptions.RunContinuationsAsynchronously);
        cluster.PingAsync(Arg.Any<PingOptions>()).Returns(pendingPing.Task);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var check = new CouchbaseHealthCheck(cluster).CheckHealthAsync(CreateContext(), cancellation.Token);
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => check);
    }

    private static HealthCheckContext CreateContext() => new()
    {
        Registration = new HealthCheckRegistration("couchbase", _ => throw new InvalidOperationException(), HealthStatus.Degraded, tags: null)
    };

    private static IPingReport CreateReport(params IEndpointDiagnostics[] endpoints)
    {
        var report = Substitute.For<IPingReport>();
        report.Services.Returns(new Dictionary<string, IEnumerable<IEndpointDiagnostics>> { ["services"] = endpoints });
        return report;
    }

    private static IEndpointDiagnostics CreateEndpoint(ServiceType serviceType, ServiceState state)
    {
        var endpoint = Substitute.For<IEndpointDiagnostics>();
        endpoint.Type.Returns(serviceType);
        endpoint.State.Returns(state);
        return endpoint;
    }
}
