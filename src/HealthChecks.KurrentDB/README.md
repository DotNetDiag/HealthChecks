# KurrentDB

Checks KurrentDB over gRPC by trying to read up to one event from the end of the database-wide stream. The configured credentials need permission to read that stream.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.KurrentDB
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddKurrentDB(builder.Configuration.GetConnectionString("KurrentDB")!);
```

Set the connection string to a gRPC endpoint such as `kurrentdb://localhost:2113?tls=false` for a local insecure server. For production, configure TLS and authentication as required by the server.

## Upgrade from EventStore

Both EventStore health check packages are retired after 11.0.3. The migration guide covers the package and API changes, gRPC connection strings, and the move from legacy TCP. [Package retirements and migrations](https://github.com/DotNetDiag/HealthChecks/blob/master/docs/reference/package-retirements.md)

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.KurrentDB)
