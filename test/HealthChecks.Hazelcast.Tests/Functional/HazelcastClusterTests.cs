using DotNet.Testcontainers.Builders;
using Hazelcast;
using Hazelcast.Networking;

namespace HealthChecks.Hazelcast.Tests.Functional;

public sealed class HazelcastClusterTests
{
    [Fact]
    public async Task TracksClusterAvailabilityUsingTheSameClient()
    {
        const ushort port = 5701;
        using var testDeadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        testDeadline.CancelAfter(TimeSpan.FromMinutes(2));
        var cancellationToken = testDeadline.Token;
        await using var container = new ContainerBuilder("docker.io/hazelcast/hazelcast:5.6.0")
            .WithPortBinding(port, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(port))
            .Build();
        await container.StartAsync(cancellationToken);

        await using var client = await HazelcastClientFactory.StartNewClientAsync(options =>
        {
            options.ClusterName = "dev";
            options.Networking.Addresses.Clear();
            options.Networking.Addresses.Add($"{container.Hostname}:{container.GetMappedPublicPort(port)}");
            options.Networking.ReconnectMode = ReconnectMode.DoNotReconnect;
        }, cancellationToken);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(client);
        services.AddHealthChecks().AddHazelcast(
            optionsFactory: _ => new HazelcastHealthCheckOptions { CheckDistributedObjects = true },
            timeout: TimeSpan.FromSeconds(5));
        await using var serviceProvider = services.BuildServiceProvider();
        var healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();

        var available = await healthCheckService.CheckHealthAsync(cancellationToken);
        available.Entries["hazelcast"].Status.ShouldBe(HealthStatus.Healthy);

        await container.StopAsync(cancellationToken);
        for (int attempt = 0; attempt < 100 && client.IsConnected; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
        }

        var unavailable = await healthCheckService.CheckHealthAsync(cancellationToken);
        unavailable.Entries["hazelcast"].Status.ShouldBe(HealthStatus.Unhealthy);
    }
}
