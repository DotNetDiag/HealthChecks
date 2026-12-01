using Azure;
using Azure.Security.KeyVault.Keys;
using NSubstitute;

namespace HealthChecks.Azure.KeyVault.Keys.Tests.Functional;

public class KeysBehaviorTests
{
    [Theory]
    [InlineData(false, 404, "KeyNotFound", HealthStatus.Healthy)]
    [InlineData(true, 404, "KeyNotFound", HealthStatus.Degraded)]
    [InlineData(false, 404, "UnexpectedError", HealthStatus.Degraded)]
    [InlineData(false, 403, "Forbidden", HealthStatus.Degraded)]
    public async Task ReportsMissingResourceAccordingToOptions(bool requireResource, int status, string errorCode, HealthStatus expected)
    {
        var client = new TestClient(new RequestFailedException(status, "Test failure", errorCode, null));
        var check = new AzureKeyVaultKeysHealthCheck(client, new AzureKeyVaultKeysHealthCheckOptions
        {
            KeyName = "application-key",
            RequireResource = requireResource
        });
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration("vault", check, HealthStatus.Degraded, tags: null)
        };

        var result = await check.CheckHealthAsync(context, TestContext.Current.CancellationToken);

        client.RequestedName.ShouldBe("application-key");
        result.Status.ShouldBe(expected);
    }

    [Fact]
    public async Task ReportsHealthyWhenTheRequiredResourceIsRead()
    {
        var client = new TestClient();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<KeyClient>(client);
        services.AddHealthChecks().AddAzureKeyVaultKeys(
            clientFactory: _ => null!,
            optionsFactory: _ => new AzureKeyVaultKeysHealthCheckOptions
            {
                KeyName = "application-key",
                RequireResource = true
            });

        await using var provider = services.BuildServiceProvider();
        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(TestContext.Current.CancellationToken);

        report.Status.ShouldBe(HealthStatus.Healthy);
        client.RequestedName.ShouldBe("application-key");
    }

    [Fact]
    public async Task PropagatesCancellationFromTheClient()
    {
        var check = new AzureKeyVaultKeysHealthCheck(new TestClient());
        var token = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => check.CheckHealthAsync(new HealthCheckContext(), token));
    }

    private sealed class TestClient(Exception? error = null) : KeyClient
    {
        public string? RequestedName { get; private set; }

        public override Task<Response<KeyVaultKey>> GetKeyAsync(string name, string? version = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestedName = name;
            return error is null
                ? Task.FromResult(Substitute.For<Response<KeyVaultKey>>())
                : Task.FromException<Response<KeyVaultKey>>(error);
        }
    }
}
