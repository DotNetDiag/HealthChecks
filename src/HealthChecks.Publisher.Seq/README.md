# Seq health publisher

Sends ASP.NET Core health reports to Seq as events.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Publisher.Seq
```

## Use

```csharp
builder.Services.AddHealthChecks().AddSeqPublisher(options =>
{
    options.Endpoint = builder.Configuration["Seq:Endpoint"]!;
    options.ApiKey = builder.Configuration["Seq:ApiKey"];
});
```

Configure the Seq ingestion endpoint and supply an ingestion key if required.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Publisher.Seq)
