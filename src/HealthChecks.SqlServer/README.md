# SQL Server

Opens a SQL Server connection and executes a health query.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.SqlServer
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetConnectionString("SqlServer")!);
```

Set `healthQuery` when readiness depends on a specific database object or read operation.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.SqlServer)
