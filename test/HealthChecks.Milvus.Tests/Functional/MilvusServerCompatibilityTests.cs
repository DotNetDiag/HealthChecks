using Milvus.Client;

namespace HealthChecks.Milvus.Tests.Functional;

public class milvus_server_compatibility_should
{
    [Theory]
    [InlineData("v2.6.2")]
    [InlineData("v3.0.1")]
    public async Task report_the_server_as_healthy(string tag)
    {
        await using var container = await MilvusContainerFixture.CreateContainerAsync(tag);
        using var client = new MilvusClient(container.GetEndpoint());
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(client);
        services.AddHealthChecks().AddMilvus();

        using var serviceProvider = services.BuildServiceProvider();
        var healthCheck = serviceProvider.GetRequiredService<HealthCheckService>();
        var report = await healthCheck.CheckHealthAsync(TestContext.Current.CancellationToken);

        report.Status.ShouldBe(HealthStatus.Healthy);
    }
}
