# HealthChecks UI client response writer

Provides the JSON response writer expected by the HealthChecks UI dashboard.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.UI.Client
```

## Use

```csharp
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

app.MapHealthChecks("/healthz", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
```

Install this package in applications whose endpoints are monitored. Register the checks before building the application.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.UI.Client) · [HealthChecks UI manual](https://github.com/DotNetDiag/HealthChecks/blob/master/docs/reference/ui-manual.md)
