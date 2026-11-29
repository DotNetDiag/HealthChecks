# HealthChecks UI MySQL storage

Stores endpoint configuration and execution history in MySQL.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.UI.MySql.Storage
```

## Use

```csharp
builder.Services.AddHealthChecksUI()
    .AddMySqlStorage(builder.Configuration.GetConnectionString("HealthChecksUI")!);
```

Set the connection string for a database accessible from the dashboard application.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.UI.MySql.Storage) · [HealthChecks UI manual](https://github.com/DotNetDiag/HealthChecks/blob/master/docs/reference/ui-manual.md)
