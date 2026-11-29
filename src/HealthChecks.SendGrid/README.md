# SendGrid

Checks access to the SendGrid API.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.SendGrid
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddSendGrid(builder.Configuration["SendGrid:ApiKey"]!);
```

Keep the key in the application's secret store.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.SendGrid)
