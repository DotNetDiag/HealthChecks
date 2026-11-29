# Consul

Checks that a Consul server responds.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Consul
```

## Use

```csharp
builder.Services.AddHealthChecks().AddConsul(options =>
{
    options.HostName = "localhost";
    options.Port = 8500;
});
```

Set `RequireHttps` and the authentication options for your Consul endpoint.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Consul)
