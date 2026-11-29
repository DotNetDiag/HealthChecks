# System resources

Checks disk space, memory, processes, Windows services, folders, and files.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.System
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddWorkingSetHealthCheck(512 * 1024 * 1024);
```

The example limits the process working set to 512 MiB. Windows service checks require Windows.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.System)
