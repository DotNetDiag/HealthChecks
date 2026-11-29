# Prometheus health metrics

Exposes ASP.NET Core health results as metrics for Prometheus to scrape.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Prometheus.Metrics
```

## Use

```csharp
app.UseHealthChecksPrometheusExporter("/healthmetrics");
```

Register your health checks before building the app. Configure Prometheus to scrape the selected path.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Prometheus.Metrics)
