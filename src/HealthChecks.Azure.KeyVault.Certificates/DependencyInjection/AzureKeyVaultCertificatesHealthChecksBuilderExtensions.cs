using Azure.Security.KeyVault.Certificates;
using HealthChecks.Azure.KeyVault.Certificates;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods to configure <see cref="AzureKeyVaultCertificatesHealthCheck"/>.
/// </summary>
public static class AzureKeyVaultCertificatesHealthChecksBuilderExtensions
{
    private const string NAME = "azure_key_vault_certificate";

    /// <summary>
    /// Add a health check for Azure Key Vault Certificates by registering <see cref="AzureKeyVaultCertificatesHealthCheck"/> for given <paramref name="builder"/>.
    /// </summary>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/> to add <see cref="HealthCheckRegistration"/> to.</param>
    /// <param name="clientFactory">
    /// An optional factory to obtain <see cref="CertificateClient" /> instance.
    /// When not provided, <see cref="CertificateClient" /> is simply resolved from <see cref="IServiceProvider"/>.
    /// </param>
    /// <param name="optionsFactory">
    /// An optional factory to obtain <see cref="AzureKeyVaultCertificatesHealthCheckOptions"/> used by the health check.
    /// When not provided, defaults are used.
    /// </param>
    /// <param name="name">The health check name. Optional. If <c>null</c> the name 'azure_key_vault_certificate' will be used.</param>
    /// <param name="failureStatus">
    /// The <see cref="HealthStatus"/> that should be reported when the health check fails. Optional. If <c>null</c> then
    /// the default status of <see cref="HealthStatus.Unhealthy"/> will be reported.
    /// </param>
    /// <param name="tags">A list of tags that can be used to filter sets of health checks. Optional.</param>
    /// <param name="timeout">An optional <see cref="TimeSpan"/> representing the timeout of the check.</param>
    /// <returns>The specified <paramref name="builder"/>.</returns>
    public static IHealthChecksBuilder AddAzureKeyVaultCertificates(
        this IHealthChecksBuilder builder,
        Func<IServiceProvider, CertificateClient>? clientFactory = default,
        Func<IServiceProvider, AzureKeyVaultCertificatesHealthCheckOptions>? optionsFactory = default,
        string? name = NAME,
        HealthStatus? failureStatus = default,
        IEnumerable<string>? tags = default,
        TimeSpan? timeout = default)
    {
        return builder.Add(new HealthCheckRegistration(
           name ?? NAME,
           sp => new AzureKeyVaultCertificatesHealthCheck(
                    certificateClient: clientFactory?.Invoke(sp) ?? sp.GetRequiredService<CertificateClient>(),
                    options: optionsFactory?.Invoke(sp)),
           failureStatus,
           tags,
           timeout));
    }
}
