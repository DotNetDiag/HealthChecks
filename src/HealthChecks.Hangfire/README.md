# Hangfire

Checks Hangfire job storage, failed jobs, and available workers.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Hangfire
```

## Use

```csharp
builder.Services.AddHealthChecks().AddHangfire(options =>
{
    options.MaximumJobsFailed = 10;
    options.MinimumAvailableServers = 1;
});
```

Configure Hangfire job storage before running the check. Choose thresholds for the deployment.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Hangfire)
