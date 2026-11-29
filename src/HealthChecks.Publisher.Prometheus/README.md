# Prometheus Pushgateway health publisher

Sends ASP.NET Core health reports to a Prometheus Pushgateway. This publisher is deprecated.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Publisher.Prometheus
```

## Use

```csharp
builder.Services.AddHealthChecks().AddPrometheusGatewayPublisher(
    endpoint: "http://localhost:9091",
    job: "example-backend");
```

Use `DotNetDiag.HealthChecks.Prometheus.Metrics` when configuring a Prometheus scrape endpoint.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Publisher.Prometheus)
