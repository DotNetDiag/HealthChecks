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

- If you use `DotNetDiag.HealthChecks.EventStore.gRPC`, replace that package with `DotNetDiag.HealthChecks.KurrentDB` and change `AddEventStore` to `AddKurrentDB`. The client also accepts legacy `esdb://` gRPC connection strings. If your health endpoint selects checks by name, set `name: "eventstore"` to keep its previous registration name. The package targets .NET 8, .NET 10 and .NET 11.
- If you use `DotNetDiag.HealthChecks.EventStore` with the legacy TCP protocol, you can keep using your installed version. To move to KurrentDB, enable a gRPC endpoint on a supported server and replace the old TCP connection string and separate login arguments with a gRPC connection string. Applications that need .NET Standard 2.0 can stay on the existing TCP package version.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.KurrentDB)
