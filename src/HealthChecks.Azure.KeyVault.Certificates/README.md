# DotNetDiag.HealthChecks.Azure.KeyVault.Certificates

Check Azure Key Vault certificates with the application's existing `CertificateClient`.

```shell
dotnet add package DotNetDiag.HealthChecks.Azure.KeyVault.Certificates
```

```csharp
using Azure.Identity;
using Azure.Security.KeyVault.Certificates;
using HealthChecks.Azure.KeyVault.Certificates;

builder.Services.AddSingleton(_ =>
    new CertificateClient(new Uri("https://example.vault.azure.net/"), new DefaultAzureCredential()));

builder.Services.AddHealthChecks()
    .AddAzureKeyVaultCertificates(optionsFactory: _ => new AzureKeyVaultCertificatesHealthCheckOptions
    {
        CertificateName = "application-certificate",
        RequireResource = true
    });
```

The check reads the named certificate. Grant the client permission to read certificates.
By default the probe checks service reachability. A `404` with Azure's
`CertificateNotFound` error still indicates that the vault responded.
Set `RequireResource` to also require the named resource. Authorization failures,
unexpected responses and a missing required resource use the configured failure status.
The check performs no writes.
