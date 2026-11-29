# Dapr

Checks the Dapr sidecar through `DaprClient`.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Dapr
```

## Use

```csharp
builder.Services.AddHealthChecks().AddDapr();
```

Run the application with its Dapr sidecar. Pass a configured client if you need nondefault endpoints.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Dapr)
