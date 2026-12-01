namespace HealthChecks.Azure.KeyVault.Certificates;

/// <summary>Options for AzureKeyVaultCertificatesHealthCheck.</summary>
public sealed class AzureKeyVaultCertificatesHealthCheckOptions
{
    /// <summary>The name of the resource to read.</summary>
    public string CertificateName
    {
        get;
        set => field = Guard.ThrowIfNull(value, throwOnEmptyString: true, paramName: nameof(CertificateName));
    } = nameof(AzureKeyVaultCertificatesHealthCheck);

    /// <summary>Requires the named resource to exist. The default is to check vault reachability.</summary>
    public bool RequireResource { get; set; }
}
