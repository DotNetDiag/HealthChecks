# RavenDB

Checks a RavenDB server and database using the configured server URLs.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.RavenDB
```

## Use

```csharp
builder.Services.AddHealthChecks().AddRavenDB(options =>
{
    options.Urls = ["http://localhost:8080"];
    options.Database = "Orders";
});
```

Provide a client certificate if RavenDB requires one.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.RavenDB)
