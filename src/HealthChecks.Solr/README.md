# Apache Solr

Checks access to a configured Solr core.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Solr
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddSolr("http://localhost:8983/solr", "products");
```

Set the server URL and the name of a core that exists on that server.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Solr)
