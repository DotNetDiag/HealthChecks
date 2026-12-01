using Testcontainers.Milvus;

namespace HealthChecks.Milvus.Tests;

public sealed class MilvusContainerFixture : IAsyncLifetime
{
    public const string Registry = "docker.io";

    public const string Image = "milvusdb/milvus";

    public const string Tag = "v2.4.13";

    public MilvusContainer? Container { get; private set; }

    public string GetConnectionString() => Container?.GetEndpoint().AbsoluteUri ??
        throw new InvalidOperationException("The test container was not initialized.");

    public async ValueTask InitializeAsync() => Container = await CreateContainerAsync(Tag);

    public async ValueTask DisposeAsync()
    {
        if (Container is not null)
        {
            await Container.DisposeAsync();
        }
    }

    public static async Task<MilvusContainer> CreateContainerAsync(string tag)
    {
        var container = new MilvusBuilder($"{Registry}/{Image}:{tag}")
            .Build();
        try
        {
            await container.StartAsync();
        }
        catch
        {
            await container.DisposeAsync();
            throw;
        }

        return container;
    }
}
