# HealthChecks UI SQL Server storage

Stores endpoint configuration and execution history in SQL Server.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.UI.SqlServer.Storage
```

## Use

```csharp
builder.Services.AddHealthChecksUI()
    .AddSqlServerStorage(builder.Configuration.GetConnectionString("HealthChecksUI")!);
```

Set the connection string for a database accessible from the dashboard application.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.UI.SqlServer.Storage) · [HealthChecks UI manual](https://github.com/DotNetDiag/HealthChecks/blob/master/docs/reference/ui-manual.md)
