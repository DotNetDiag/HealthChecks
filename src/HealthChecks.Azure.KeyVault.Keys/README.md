# DotNetDiag.HealthChecks.Azure.KeyVault.Keys

Check Azure Key Vault keys with the application's existing `KeyClient`.

```shell
dotnet add package DotNetDiag.HealthChecks.Azure.KeyVault.Keys
```

```csharp
using Azure.Identity;
using Azure.Security.KeyVault.Keys;
using HealthChecks.Azure.KeyVault.Keys;

builder.Services.AddSingleton(_ =>
    new KeyClient(new Uri("https://example.vault.azure.net/"), new DefaultAzureCredential()));

builder.Services.AddHealthChecks()
    .AddAzureKeyVaultKeys(optionsFactory: _ => new AzureKeyVaultKeysHealthCheckOptions
    {
        KeyName = "application-key",
        RequireResource = true
    });
```

The check reads the named key. Grant the client permission to read keys.
By default the probe checks service reachability. A `404` with Azure's
`KeyNotFound` error still indicates that the vault responded.
Set `RequireResource` to also require the named resource. Authorization failures,
unexpected responses and a missing required resource use the configured failure status.
The check performs no writes.
