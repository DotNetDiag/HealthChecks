# URI health checks

Checks one or more HTTP endpoints and evaluates their response status codes.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Uris
```

## Use

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks().AddUrlGroup(
    new Uri("https://example.com/"),
    name: "public-site",
    tags: ["ready"],
    timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();
app.MapHealthChecks("/healthz");
app.Run();
```

The default accepted status range is 200–299. Use the options overload to set an expected range or individual URI timeouts.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Uris)
