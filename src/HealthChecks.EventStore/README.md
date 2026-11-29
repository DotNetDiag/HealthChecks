# EventStore TCP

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
