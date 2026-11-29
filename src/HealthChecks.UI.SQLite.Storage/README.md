# HealthChecks UI SQLite storage

Stores endpoint configuration and execution history in a SQLite database file.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.UI.SQLite.Storage
```

## Use

```csharp
builder.Services.AddHealthChecksUI().AddSqliteStorage("Data Source=healthchecks-ui.db");
```

Place the database on persistent storage if dashboard history must survive restarts.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.UI.SQLite.Storage) · [HealthChecks UI manual](https://github.com/DotNetDiag/HealthChecks/blob/master/docs/reference/ui-manual.md)
