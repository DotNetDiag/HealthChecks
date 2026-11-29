# Azure AI Search

Checks access to a configured Azure AI Search index.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.AzureSearch
```

## Use

```csharp
builder.Services.AddHealthChecks().AddAzureSearch(options =>
{
    options.Endpoint = builder.Configuration["Search:Endpoint"]!;
    options.IndexName = builder.Configuration["Search:IndexName"]!;
    options.AuthKey = builder.Configuration["Search:ApiKey"];
});
```

Set `TokenCredential` when using Azure identity.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.AzureSearch)
