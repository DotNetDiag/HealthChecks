# DotNetDiag.HealthChecks.Publisher.File

Publish health check status to a local file from a .NET Worker or any Generic Host. Kubernetes `exec` probes can check that the file exists and was updated recently.

```shell
dotnet add package DotNetDiag.HealthChecks.Publisher.File
```

## Register a publisher

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.Configure<HealthCheckPublisherOptions>(options =>
{
    options.Delay = TimeSpan.FromSeconds(2);
    options.Period = TimeSpan.FromSeconds(15);
    options.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHealthChecks()
    .AddCheck<WorkerLoopHealthCheck>("worker-loop")
    .AddFilePublisher(options =>
    {
        options.FilePath = "/tmp/worker-live";
        options.HealthCheckNames.Add("worker-loop");
    });

await builder.Build().RunAsync();
```

`WorkerLoopHealthCheck` is an application check that observes progress of the worker loop. `FilePath` defaults to `healthcheck` in the system temporary directory. Configure a path in a writable directory local to the container and give each publisher its own file.

The publisher replaces the file with UTF-8 JSON when the status is `Healthy`. A `Degraded` or `Unhealthy` status removes the file. The JSON contains the evaluated status and the check names and statuses.

```json
{"status":"Healthy","checks":{"worker-loop":"Healthy"}}
```

Leave `HealthCheckNames` empty to use the aggregate status of each nonempty report. This is suitable when the host publishes a single check group. For a named selection, the publisher evaluates only the selected checks, and all of them must be present in the same report. Give those checks the same publishing schedule and include them in the host-wide `HealthCheckPublisherOptions.Predicate` if you configure one. An empty or incomplete report leaves the file to expire.

For separate liveness and readiness signals, register two publishers with different paths and check names. Use liveness for problems a container restart can resolve and readiness for conditions such as unavailable external dependencies.

## Kubernetes exec probe

This example allows up to 60 seconds between successful file updates with a 15-second publisher period. It uses the container's `sh`, `stat` and `date` commands. Use a `startupProbe` if the worker needs longer to initialize. The file should reside on storage with the container's lifetime so it starts absent on a container restart.

```yaml
livenessProbe:
  exec:
    command:
      - sh
      - -ec
      - |
        file=/tmp/worker-live
        test -f "$file"
        modified=$(stat -c %Y "$file")
        now=$(date +%s)
        test "$now" -ge "$modified"
        test "$((now - modified))" -le 60
  initialDelaySeconds: 10
  periodSeconds: 15
  timeoutSeconds: 2
  failureThreshold: 3
```
