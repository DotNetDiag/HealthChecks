# Kafka

Checks Kafka by producing a message to a topic.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Kafka
```

## Use

```csharp
builder.Services.AddHealthChecks().AddKafka(
    options => options.BootstrapServers = builder.Configuration["Kafka:BootstrapServers"],
    topic: "healthchecks");
```

Grant the producer permission to write to the health check topic.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Kafka)
