# SQLite

Opens a SQLite connection and executes a health query.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Sqlite
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddSqlite("Data Source=app.db;Mode=ReadOnly");
```

Point the check at the database used by the app. Read-only mode requires an existing database.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Sqlite)
