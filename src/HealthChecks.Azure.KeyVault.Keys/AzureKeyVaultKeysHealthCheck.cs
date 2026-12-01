using Azure;
using Azure.Security.KeyVault.Keys;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthChecks.Azure.KeyVault.Keys;

/// <summary>
/// Checks Azure Key Vault keys using the application's SDK client.
/// </summary>
public sealed class AzureKeyVaultKeysHealthCheck : IHealthCheck
{
    private readonly KeyClient _client;
    private readonly AzureKeyVaultKeysHealthCheckOptions _options;

    /// <summary>Creates a check using a shared KeyClient.</summary>
    public AzureKeyVaultKeysHealthCheck(KeyClient keyClient, AzureKeyVaultKeysHealthCheckOptions? options = default)
    {
        _client = Guard.ThrowIfNull(keyClient);
        _options = options ?? new AzureKeyVaultKeysHealthCheckOptions();
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        string resourceName = _options.KeyName;

        try
        {
            await _client.GetKeyAsync(resourceName, cancellationToken: cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
        catch (RequestFailedException ex) when (!_options.RequireResource && ex.Status == 404 && ex.ErrorCode == "KeyNotFound")
        {
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, exception: ex);
        }
    }
}
