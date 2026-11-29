# Network services

Checks TCP, DNS, ping, TLS, FTP, SFTP, IMAP, and SMTP dependencies.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Network
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddTcpHealthCheck(options => options.AddHost("localhost", 443));
```

Use a protocol-specific registration when readiness depends on a protocol operation.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Network)
