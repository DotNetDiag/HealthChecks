# Oracle Database

Opens an Oracle connection and executes a health query.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Oracle
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddOracle(builder.Configuration.GetConnectionString("Oracle")!);
```

Use a connection identity with permission to execute the default query or the query supplied through `healthQuery`.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Oracle)
