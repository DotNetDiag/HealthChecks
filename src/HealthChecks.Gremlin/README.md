# Gremlin

Checks connectivity to a Gremlin graph server.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Gremlin
```

## Use

```csharp
builder.Services.AddHealthChecks().AddGremlin(_ => new HealthChecks.Gremlin.GremlinOptions
{
    Hostname = "localhost",
    Port = 8182
});
```

Set `EnableSsl` for a TLS endpoint.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Gremlin)
