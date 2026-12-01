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

### Redis Sentinel

List the Sentinel endpoints and set `serviceName` to the monitored Redis service.

```csharp
builder.Services.AddHealthChecks()
    .AddRedis("sentinel-1:26379,sentinel-2:26379,sentinel-3:26379,serviceName=mymaster",
        timeout: TimeSpan.FromSeconds(5));
```

StackExchange.Redis discovers the primary and tracks promotions. The health check pings the current primary. It can report a failure while no primary is reachable and recover after promotion, even if a Redis replica stays offline.

To reuse your application's connection, supply the managed data multiplexer from `ConnectionMultiplexer.Connect` with these options or from `GetSentinelMasterConnection`.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Redis)
