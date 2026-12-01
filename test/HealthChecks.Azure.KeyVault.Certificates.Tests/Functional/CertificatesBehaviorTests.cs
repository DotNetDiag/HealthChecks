using Azure;
using Azure.Security.KeyVault.Certificates;

namespace HealthChecks.Azure.KeyVault.Certificates.Tests.Functional;

public class CertificatesBehaviorTests
{
    [Theory]
    [InlineData(false, 404, "CertificateNotFound", HealthStatus.Healthy)]
    [InlineData(true, 404, "CertificateNotFound", HealthStatus.Degraded)]
    [InlineData(false, 404, "UnexpectedError", HealthStatus.Degraded)]
    [InlineData(false, 403, "Forbidden", HealthStatus.Degraded)]
    public async Task ReportsMissingResourceAccordingToOptions(bool requireResource, int status, string errorCode, HealthStatus expected)
    {
        var client = new FailingClient(new RequestFailedException(status, "Test failure", errorCode, null));
        var check = new AzureKeyVaultCertificatesHealthCheck(client, new AzureKeyVaultCertificatesHealthCheckOptions
        {
            CertificateName = "application-certificate",
            RequireResource = requireResource
        });
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration("vault", check, HealthStatus.Degraded, tags: null)
        };

        var result = await check.CheckHealthAsync(context, TestContext.Current.CancellationToken);

        client.RequestedName.ShouldBe("application-certificate");
        result.Status.ShouldBe(expected);
    }

    private sealed class FailingClient(RequestFailedException error) : CertificateClient
    {
        public string? RequestedName { get; private set; }

        public override Task<Response<KeyVaultCertificateWithPolicy>> GetCertificateAsync(string name, CancellationToken cancellationToken = default)
        {
            RequestedName = name;
            return Task.FromException<Response<KeyVaultCertificateWithPolicy>>(error);
        }
    }
}
