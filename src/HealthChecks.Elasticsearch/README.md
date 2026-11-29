# Elasticsearch

Checks the configured Elasticsearch endpoint.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Elasticsearch
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddElasticsearch(builder.Configuration["Elasticsearch:Url"]!);
```

Use the options or client factory overload for an authenticated cluster.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Elasticsearch)
