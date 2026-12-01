using Testcontainers.Couchbase;

namespace HealthChecks.Couchbase.Tests;

public sealed class CouchbaseContainerFixture : IAsyncLifetime
{
    private readonly CouchbaseContainer _container = new CouchbaseBuilder("couchbase:community-7.6.2").Build();

    public string ConnectionString => _container.GetConnectionString();

    public string BucketName => _container.Buckets.Single().Name;

    public async ValueTask InitializeAsync()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancellation.CancelAfter(TimeSpan.FromMinutes(3));
        await _container.StartAsync(cancellation.Token);
    }

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
