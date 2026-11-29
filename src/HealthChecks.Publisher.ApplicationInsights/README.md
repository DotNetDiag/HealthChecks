# Application Insights health publisher

Sends ASP.NET Core health reports to Application Insights.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Publisher.ApplicationInsights
```

## Use

```csharp
builder.Services.AddHealthChecks().AddApplicationInsightsPublisher(
    connectionString: builder.Configuration["ApplicationInsights:ConnectionString"]);
```

Set `saveDetailedReport` for additional check details or `excludeHealthyReports` to publish only reports that are not healthy.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Publisher.ApplicationInsights)
