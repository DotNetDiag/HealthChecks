# HealthChecks UI in-memory storage

Stores dashboard records in an in-memory EF Core database.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.UI.InMemory.Storage
```

## Use

```csharp
builder.Services.AddHealthChecksUI().AddInMemoryStorage();
```

Install the UI package to host the dashboard. In-memory history lasts for the lifetime of the application process.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.UI.InMemory.Storage) · [HealthChecks UI manual](https://github.com/DotNetDiag/HealthChecks/blob/master/docs/reference/ui-manual.md)
