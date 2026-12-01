using Hazelcast;
using Hazelcast.Exceptions;
using Hazelcast.Models;
using NSubstitute;

namespace HealthChecks.Hazelcast.Tests;

public sealed class HazelcastHealthCheckTests
{
    [Theory]
    [InlineData(false, true, HealthStatus.Degraded)]
    [InlineData(true, false, HealthStatus.Degraded)]
    [InlineData(true, true, HealthStatus.Healthy)]
    public async Task ReportsClientConnectionState(bool active, bool connected, HealthStatus expectedStatus)
    {
        var client = Substitute.For<IHazelcastClient>();
        client.IsActive.Returns(active);
        client.IsConnected.Returns(connected);

        var check = new HazelcastHealthCheck(client);
        var result = await check.CheckHealthAsync(CreateContext(check), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(expectedStatus);
        _ = client.DidNotReceive().GetDistributedObjectsAsync();
        _ = client.DidNotReceive().DisposeAsync();
    }

    [Fact]
    public async Task ResolvesClientAndOptionsFromTheFactories()
    {
        var client = Substitute.For<IHazelcastClient>();
        client.IsActive.Returns(true);
        client.IsConnected.Returns(true);
        client.GetDistributedObjectsAsync().Returns(Task.FromResult<IReadOnlyCollection<DistributedObjectInfo>>([]));
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddKeyedSingleton("cache", client);
        services.AddHealthChecks().AddHazelcast(
            clientFactory: sp => sp.GetRequiredKeyedService<IHazelcastClient>("cache"),
            optionsFactory: _ => new HazelcastHealthCheckOptions { CheckDistributedObjects = true });

        await using var serviceProvider = services.BuildServiceProvider();
        var healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();
        var result = await healthCheckService.CheckHealthAsync(TestContext.Current.CancellationToken);

        result.Entries["hazelcast"].Status.ShouldBe(HealthStatus.Healthy);
        _ = client.Received(1).GetDistributedObjectsAsync();
        _ = client.DidNotReceive().DisposeAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReturnsFailureStatusWhenTheMetadataRequestFails(bool timedOut)
    {
        var client = Substitute.For<IHazelcastClient>();
        client.IsActive.Returns(true);
        client.IsConnected.Returns(true);
        Exception exception = timedOut
            ? new TimeoutException("Metadata request timed out.")
            : new HazelcastException("Metadata is unavailable.");
        client.GetDistributedObjectsAsync().Returns(Task.FromException<IReadOnlyCollection<DistributedObjectInfo>>(exception));
        var check = new HazelcastHealthCheck(client, new HazelcastHealthCheckOptions { CheckDistributedObjects = true });

        var result = await check.CheckHealthAsync(CreateContext(check), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Exception.ShouldBeSameAs(exception);
    }

    [Fact]
    public async Task HonorsCancellationWhileWaitingForMetadata()
    {
        var client = Substitute.For<IHazelcastClient>();
        client.IsActive.Returns(true);
        client.IsConnected.Returns(true);
        var metadata = new TaskCompletionSource<IReadOnlyCollection<DistributedObjectInfo>>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.GetDistributedObjectsAsync().Returns(metadata.Task);
        var check = new HazelcastHealthCheck(client, new HazelcastHealthCheckOptions { CheckDistributedObjects = true });
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var result = check.CheckHealthAsync(CreateContext(check), cancellation.Token);
        result.IsCompleted.ShouldBeFalse();
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => result);
        metadata.SetResult([]);
    }

    private static HealthCheckContext CreateContext(HazelcastHealthCheck check) =>
        new() { Registration = new HealthCheckRegistration("hazelcast", check, HealthStatus.Degraded, null) };
}
