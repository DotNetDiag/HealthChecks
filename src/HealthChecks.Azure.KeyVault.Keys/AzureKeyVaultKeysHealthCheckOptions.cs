namespace HealthChecks.Azure.KeyVault.Keys;

/// <summary>Options for AzureKeyVaultKeysHealthCheck.</summary>
public sealed class AzureKeyVaultKeysHealthCheckOptions
{
    /// <summary>The name of the resource to read.</summary>
    public string KeyName
    {
        get;
        set => field = Guard.ThrowIfNull(value, throwOnEmptyString: true, paramName: nameof(KeyName));
    } = nameof(AzureKeyVaultKeysHealthCheck);

    /// <summary>Requires the named resource to exist. The default is to check vault reachability.</summary>
    public bool RequireResource { get; set; }
}
