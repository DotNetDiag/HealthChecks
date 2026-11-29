# HealthChecks UI PostgreSQL storage

Stores endpoint configuration and execution history in PostgreSQL.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.UI.PostgreSQL.Storage
```

## Use

```csharp
builder.Services.AddHealthChecksUI()
    .AddPostgreSqlStorage(builder.Configuration.GetConnectionString("HealthChecksUI")!);
```

Set the connection string for a database accessible from the dashboard application.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.UI.PostgreSQL.Storage) · [HealthChecks UI manual](https://github.com/DotNetDiag/HealthChecks/blob/master/docs/reference/ui-manual.md)
