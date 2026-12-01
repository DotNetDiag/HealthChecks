using Azure;
using Azure.Security.KeyVault.Keys;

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
        var client = new FailingClient(new RequestFailedException(status, "Test failure", errorCode, null));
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

    private sealed class FailingClient(RequestFailedException error) : KeyClient
    {
        public string? RequestedName { get; private set; }

        public override Task<Response<KeyVaultKey>> GetKeyAsync(string name, string? version = null, CancellationToken cancellationToken = default)
        {
            RequestedName = name;
            return Task.FromException<Response<KeyVaultKey>>(error);
        }
    }
}
