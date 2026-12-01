using Azure;
using Azure.Security.KeyVault.Certificates;
using NSubstitute;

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
        var client = new TestClient(new RequestFailedException(status, "Test failure", errorCode, null));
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

    [Fact]
    public async Task ReportsHealthyWhenTheRequiredResourceIsRead()
    {
        var client = new TestClient();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<CertificateClient>(client);
        services.AddHealthChecks().AddAzureKeyVaultCertificates(
            clientFactory: _ => null!,
            optionsFactory: _ => new AzureKeyVaultCertificatesHealthCheckOptions
            {
                CertificateName = "application-certificate",
                RequireResource = true
            });

        await using var provider = services.BuildServiceProvider();
        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(TestContext.Current.CancellationToken);

        report.Status.ShouldBe(HealthStatus.Healthy);
        client.RequestedName.ShouldBe("application-certificate");
    }

    [Fact]
    public async Task PropagatesCancellationFromTheClient()
    {
        var check = new AzureKeyVaultCertificatesHealthCheck(new TestClient());
        var token = new CancellationToken(canceled: true);

        await Should.ThrowAsync<OperationCanceledException>(() => check.CheckHealthAsync(new HealthCheckContext(), token));
    }

    private sealed class TestClient(Exception? error = null) : CertificateClient
    {
        public string? RequestedName { get; private set; }

        public override Task<Response<KeyVaultCertificateWithPolicy>> GetCertificateAsync(string name, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestedName = name;
            return error is null
                ? Task.FromResult(Substitute.For<Response<KeyVaultCertificateWithPolicy>>())
                : Task.FromException<Response<KeyVaultCertificateWithPolicy>>(error);
        }
    }
}
