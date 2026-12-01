using Azure;
using Azure.Security.KeyVault.Certificates;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthChecks.Azure.KeyVault.Certificates;

/// <summary>
/// Checks Azure Key Vault certificates using the application's SDK client.
/// </summary>
public sealed class AzureKeyVaultCertificatesHealthCheck : IHealthCheck
{
    private readonly CertificateClient _client;
    private readonly AzureKeyVaultCertificatesHealthCheckOptions _options;

    /// <summary>Creates a check using a shared CertificateClient.</summary>
    public AzureKeyVaultCertificatesHealthCheck(CertificateClient certificateClient, AzureKeyVaultCertificatesHealthCheckOptions? options = default)
    {
        _client = Guard.ThrowIfNull(certificateClient);
        _options = options ?? new AzureKeyVaultCertificatesHealthCheckOptions();
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        string resourceName = _options.CertificateName;

        try
        {
            await _client.GetCertificateAsync(resourceName, cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
        catch (RequestFailedException ex) when (!_options.RequireResource && ex.Status == 404 && ex.ErrorCode == "CertificateNotFound")
        {
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, exception: ex);
        }
    }
}
