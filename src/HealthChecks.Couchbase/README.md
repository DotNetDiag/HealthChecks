# DotNetDiag.HealthChecks.Couchbase

Check Couchbase availability using the official .NET SDK. The check sends an SDK ping and requires at least one successful response for each selected service. The default service is Key/Value.

```shell
dotnet add package DotNetDiag.HealthChecks.Couchbase
```

Register an existing, application-owned `Couchbase.ICluster` in DI. The check uses the same cluster and leaves its lifetime to the application.

```csharp
using Couchbase;
using Microsoft.Extensions.DependencyInjection;

builder.Services.AddHealthChecks()
    .AddCouchbase(timeout: TimeSpan.FromSeconds(5));
```

To select a cluster registered under another service and open a specific bucket, use factories. For example, this check requires the Key/Value and Query services.

```csharp
using Couchbase;
using HealthChecks.Couchbase;
using Microsoft.Extensions.DependencyInjection;

builder.Services.AddHealthChecks()
    .AddCouchbase(
        clusterFactory: services => services.GetRequiredKeyedService<ICluster>("orders"),
        optionsFactory: _ => new CouchbaseHealthCheckOptions
        {
            BucketName = "orders",
            ServiceTypes = { ServiceType.Query }
        },
        name: "orders-couchbase",
        tags: ["ready"],
        timeout: TimeSpan.FromSeconds(5));
```

`ServiceTypes` is initialized with `ServiceType.KeyValue`. Clear it before adding service types if the check should omit Key/Value. A missing bucket or a selected service without a successful response reports the configured failure status. Use a bucket that the application's Couchbase identity can access.

The package uses the SDK diagnostics report and covers the active probe behavior discussed in [the Couchbase proposal](https://github.com/Xabaril/AspNetCore.Diagnostics.HealthChecks/issues/2486). The [Couchbase Aspire checks](https://github.com/couchbaselabs/couchbase-aspire/tree/main/src/Couchbase.HealthChecks) provided a reference for the SDK's cluster and bucket probe modes.
