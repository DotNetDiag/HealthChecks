using System.Net;
using System.Net.Sockets;
using DotNet.Testcontainers.Builders;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace HealthChecks.Redis.Tests.Functional;

public class RedisSentinelHealthCheckTests
{
    [Fact]
    public async Task Follows_promotions_and_requires_a_reachable_primary()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancellation.CancelAfter(TimeSpan.FromSeconds(60));
        var cancellationToken = cancellation.Token;
        var (primaryPort, replicaPort, sentinelPort) = GetDistinctPorts();
        const string serviceName = "mymaster";
        string startCommand = string.Join(" && ",
            $"redis-server --port {primaryPort} --repl-diskless-sync-delay 0 --daemonize yes",
            $"redis-server --port {replicaPort} --replicaof 127.0.0.1 {primaryPort} --daemonize yes",
            $"printf '%s\\n' 'port {sentinelPort}' 'sentinel monitor {serviceName} 127.0.0.1 {primaryPort} 1' 'sentinel down-after-milliseconds {serviceName} 60000' > /tmp/sentinel.conf",
            "exec redis-server /tmp/sentinel.conf --sentinel");

        // Redis advertises the data node's port via Sentinel. Map the same port on the host.
        await using var container = new ContainerBuilder($"{RedisContainerFixture.Registry}/{RedisContainerFixture.Image}:{RedisContainerFixture.Tag}")
            .WithPortBinding(primaryPort, primaryPort)
            .WithPortBinding(replicaPort, replicaPort)
            .WithPortBinding(sentinelPort, sentinelPort)
            .WithCommand("sh", "-ec", startCommand)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted(
                "sh", "-ec", $"redis-cli -p {sentinelPort} SENTINEL replicas {serviceName} | grep -Fxq '{replicaPort}'"))
            .Build();

        await container.StartAsync(cancellationToken);

        var connectionString = $"127.0.0.1:{sentinelPort},serviceName={serviceName},abortConnect=false,asyncTimeout=1000,connectTimeout=5000,configCheckSeconds=1";
        var configuration = ConfigurationOptions.Parse(connectionString);
        configuration.BacklogPolicy = BacklogPolicy.FailFast;
        configuration.ClientName = "app,connectTimeout=not-an-int";
        using var connection = await ConnectionMultiplexer.ConnectAsync(configuration).WaitAsync(cancellationToken);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHealthChecks()
            .AddRedis(connectionString, name: "connection-string", failureStatus: HealthStatus.Degraded, timeout: TimeSpan.FromSeconds(2))
            .AddRedis(connection, name: "shared-connection", failureStatus: HealthStatus.Degraded, timeout: TimeSpan.FromSeconds(2));
        using var provider = services.BuildServiceProvider();
        var checks = provider.GetRequiredService<HealthCheckService>();

        var initialReport = await checks.CheckHealthAsync(cancellationToken);
        initialReport.Status.ShouldBe(HealthStatus.Healthy);

        var stopPrimary = await container.ExecAsync(["redis-cli", "-p", primaryPort.ToString(), "SHUTDOWN", "NOSAVE"], cancellationToken);
        stopPrimary.ExitCode.ShouldBe(0);

        var promoted = new IPEndPoint(IPAddress.Loopback, replicaPort);
        var newPrimary = connection.GetServer(promoted);
        newPrimary.IsReplica.ShouldBeTrue();

        var failoverReport = await checks.CheckHealthAsync(cancellationToken);
        failoverReport.Entries["connection-string"].Status.ShouldBe(HealthStatus.Degraded);
        failoverReport.Entries["shared-connection"].Status.ShouldBe(HealthStatus.Degraded);

        var failover = await container.ExecAsync(["redis-cli", "-p", sentinelPort.ToString(), "SENTINEL", "FAILOVER", serviceName], cancellationToken);
        failover.Stdout.Trim().ShouldBe("OK");

        var recoveredReport = failoverReport;
        for (int attempt = 0; attempt < 120 && recoveredReport.Status != HealthStatus.Healthy; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
            recoveredReport = await checks.CheckHealthAsync(cancellationToken);
        }

        newPrimary.IsConnected.ShouldBeTrue();
        newPrimary.IsReplica.ShouldBeFalse();
        recoveredReport.Entries["connection-string"].Status.ShouldBe(HealthStatus.Healthy);
        recoveredReport.Entries["shared-connection"].Status.ShouldBe(HealthStatus.Healthy);
    }

    [Theory]
    [InlineData("auth,connectTimeout=not-an-int")]
    [InlineData("auth,serviceName=misleading")]
    public async Task Probes_a_standalone_connection_created_with_option_delimiters_in_its_password(string password)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(25));
        await using var container = new RedisBuilder($"{RedisContainerFixture.Registry}/{RedisContainerFixture.Image}:{RedisContainerFixture.Tag}")
            .WithCommand("redis-server", "--requirepass", password)
            .Build();
        await container.StartAsync(timeout.Token);
        var configuration = ConfigurationOptions.Parse(container.GetConnectionString());
        configuration.Password = password;
        using var connection = await ConnectionMultiplexer.ConnectAsync(configuration).WaitAsync(timeout.Token);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHealthChecks()
            .AddRedis(connection, timeout: TimeSpan.FromSeconds(2));
        using var provider = services.BuildServiceProvider();
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(timeout.Token);
        report.Status.ShouldBe(HealthStatus.Healthy);
    }

    private static (int Primary, int Replica, int Sentinel) GetDistinctPorts()
    {
        using var primary = new TcpListener(IPAddress.Loopback, 0);
        using var replica = new TcpListener(IPAddress.Loopback, 0);
        using var sentinel = new TcpListener(IPAddress.Loopback, 0);
        primary.Start();
        replica.Start();
        sentinel.Start();
        return (((IPEndPoint)primary.LocalEndpoint).Port,
            ((IPEndPoint)replica.LocalEndpoint).Port,
            ((IPEndPoint)sentinel.LocalEndpoint).Port);
    }
}
