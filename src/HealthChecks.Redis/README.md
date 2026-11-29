# Redis

Checks that Redis responds through a StackExchange.Redis connection.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Redis
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!);
```

The overloads also accept an existing `IConnectionMultiplexer` or a factory. In an async factory, return a shared multiplexer and honor cancellation during setup.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Redis)
