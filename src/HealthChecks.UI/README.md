# HealthChecks UI

Hosts an ASP.NET Core dashboard that polls health endpoints and displays current status and history.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.UI
```

## Use

```csharp
builder.Services.AddHealthChecksUI(settings =>
{
    settings.AddHealthCheckEndpoint("Orders API", "https://localhost:5001/healthz");
}).AddInMemoryStorage();

var app = builder.Build();
app.MapHealthChecksUI();
app.Run();
```

Install `DotNetDiag.HealthChecks.UI.InMemory.Storage` for this example. Open `/healthchecks-ui` to view the dashboard.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.UI) · [HealthChecks UI manual](https://github.com/DotNetDiag/HealthChecks/blob/master/docs/reference/ui-manual.md)
