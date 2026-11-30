using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace HealthChecks.IoTDB.Tests;

public class IoTDBContainerFixture : IAsyncLifetime
{
    private const string Image = "apache/iotdb:2.0.2-standalone";
    private const int IoTDBPort = 6667;
    private const string ReadyMessage = "Congratulations, IoTDB DataNode is set up successfully";

    public IContainer? Container { get; private set; }

    public string GetConnectionString()
    {
        if (Container is null)
        {
            throw new InvalidOperationException("The test container was not initialized.");
        }

        var host = Container.Hostname;
        var port = Container.GetMappedPublicPort(IoTDBPort);
        return $"DataSource={host};Port={port};Username=root;Password=root";
    }

    public async ValueTask InitializeAsync() => Container = await CreateContainerAsync();

    public ValueTask DisposeAsync() => Container?.DisposeAsync() ?? ValueTask.CompletedTask;

    private static async Task<IContainer> CreateContainerAsync()
    {
        var container = new ContainerBuilder(Image)
            .WithPortBinding(IoTDBPort, true)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilExternalTcpPortIsAvailable(IoTDBPort, _ => { })
                .UntilMessageIsLogged(ReadyMessage, _ => { }))
            .Build();

        await container.StartAsync();

        return container;
    }
}
