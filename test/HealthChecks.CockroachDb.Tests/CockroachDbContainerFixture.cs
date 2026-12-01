using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;

namespace HealthChecks.CockroachDb.Tests;

public sealed class CockroachDbContainerFixture : IAsyncLifetime
{
    private const string Registry = "docker.io";

    private const string Image = "cockroachdb/cockroach";

    private const string Tag = "v26.2.3";

    private const int SqlPort = 26257;

    private const int HttpPort = 8080;

    public IContainer? Container { get; private set; }

    public string GetConnectionString()
    {
        if (Container is null)
        {
            throw new InvalidOperationException("The test container was not initialized.");
        }

        return $"Host={Container.Hostname};Port={Container.GetMappedPublicPort(SqlPort)};Username=root;Database=defaultdb;SSL Mode=Disable";
    }

    public Uri GetNodeHealthEndpoint()
    {
        if (Container is null)
        {
            throw new InvalidOperationException("The test container was not initialized.");
        }

        return GetNodeHealthEndpoint(Container);
    }

    private static Uri GetNodeHealthEndpoint(IContainer container)
    {
        return new UriBuilder("http", container.Hostname, container.GetMappedPublicPort(HttpPort), "/health")
        {
            Query = "ready=1"
        }.Uri;
    }

    public async ValueTask InitializeAsync() => Container = await CreateContainerAsync();

    public ValueTask DisposeAsync() => Container?.DisposeAsync() ?? ValueTask.CompletedTask;

    private static async Task<IContainer> CreateContainerAsync()
    {
        var container = new ContainerBuilder($"{Registry}/{Image}:{Tag}")
            .WithPortBinding(SqlPort, true)
            .WithPortBinding(HttpPort, true)
            .WithCommand(
                "start-single-node",
                "--insecure",
                $"--http-addr=0.0.0.0:{HttpPort}")
            .WithWaitStrategy(Wait.ForUnixContainer().AddCustomWaitStrategy(
                new NodeReadinessWaitStrategy(),
                wait => wait.WithRetries(45).WithInterval(TimeSpan.FromSeconds(1)).WithTimeout(TimeSpan.FromSeconds(45))))
            .Build();

        try
        {
            await container.StartAsync(TestContext.Current.CancellationToken);
            return container;
        }
        catch
        {
            await container.DisposeAsync();
            throw;
        }
    }

    private sealed class NodeReadinessWaitStrategy : IWaitUntil
    {
        private static readonly HttpClient _client = new(new HttpClientHandler { UseProxy = false })
        {
            Timeout = TimeSpan.FromSeconds(3)
        };

        public async Task<bool> UntilAsync(IContainer container)
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            try
            {
                using var response = await _client.GetAsync(GetNodeHealthEndpoint(container), cancellationToken);
                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return false;
            }
        }
    }
}
