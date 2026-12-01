# Hazelcast

Install the package with the .NET CLI.

```shell
dotnet add package DotNetDiag.HealthChecks.Hazelcast
```

Register the health check alongside your application's long-lived `IHazelcastClient`.

```csharp
builder.Services.AddHealthChecks()
    .AddHazelcast(name: "hazelcast", tags: ["ready"]);
```

By default, a check is healthy when the Hazelcast SDK reports that the client is both
active and connected. The check reads the SDK's connection state. A client that has
entered a disconnected or reconnecting state produces the configured failure status.
The health check borrows the client, and the application's registration controls its
lifetime and reconnection policy.

To add a cluster round trip, enable `CheckDistributedObjects`. This reads metadata
for the cluster's distributed objects, so its cost depends on the number of objects.
Grant the client permission to list that metadata. The configured timeout bounds
the probe's wait. The Hazelcast SDK manages an outstanding metadata request under
its own invocation policy.

```csharp
builder.Services.AddHealthChecks()
    .AddHazelcast(
        clientFactory: services => services.GetRequiredKeyedService<IHazelcastClient>("cache"),
        optionsFactory: _ => new HazelcastHealthCheckOptions { CheckDistributedObjects = true },
        name: "hazelcast-cache",
        timeout: TimeSpan.FromSeconds(3),
        tags: ["ready"]);
```
