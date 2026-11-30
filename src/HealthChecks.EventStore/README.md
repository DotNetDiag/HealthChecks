# EventStore TCP

> [!IMPORTANT]
> For new installations and upgrades, use `DotNetDiag.HealthChecks.KurrentDB` and register the check with `AddKurrentDB(...)`. Configure a gRPC endpoint and update the TCP connection string before switching. Deployments that still require legacy TCP can continue using their existing package version.
> [KurrentDB migration guide](https://github.com/DotNetDiag/HealthChecks/blob/master/src/HealthChecks.KurrentDB/README.md#upgrade-from-eventstore)

Checks an EventStore instance through the legacy TCP client.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.EventStore
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddEventStore(builder.Configuration.GetConnectionString("EventStore")!);
```

Use `DotNetDiag.HealthChecks.EventStore.gRPC` for an EventStore cluster accessed through the gRPC client.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.EventStore)
