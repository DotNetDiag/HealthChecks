# EventStore gRPC

Checks an EventStore instance through the gRPC client.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.EventStore.gRPC
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddEventStore(builder.Configuration.GetConnectionString("EventStore")!);
```

Use a gRPC connection string with the TLS and authentication settings for your server.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.EventStore.gRPC)
