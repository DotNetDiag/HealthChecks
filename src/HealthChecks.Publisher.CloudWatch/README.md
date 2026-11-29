# CloudWatch health publisher

Sends ASP.NET Core health metrics to Amazon CloudWatch.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Publisher.CloudWatch
```

## Use

```csharp
builder.Services.AddHealthChecks().AddCloudWatchPublisher(options =>
{
    options.Namespace = "Example/HealthChecks";
    options.Region = Amazon.RegionEndpoint.USEast1;
});
```

Configure AWS credentials with permission to publish metrics to the selected namespace.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Publisher.CloudWatch)
