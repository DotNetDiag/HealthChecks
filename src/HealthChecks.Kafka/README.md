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

Give each check a unique name when monitoring multiple clusters or topics. Each registration
reuses its producer across runs. Use the options factory overload to read configuration from
dependency injection:

```csharp
builder.Services.AddHealthChecks()
    .AddKafka(services =>
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        return new KafkaHealthCheckOptions
        {
            Configuration = new ProducerConfig { BootstrapServers = configuration["Kafka:Orders:BootstrapServers"] },
            Topic = "orders-healthchecks"
        };
    }, name: "kafka-orders")
    .AddKafka(
        new ProducerConfig { BootstrapServers = builder.Configuration["Kafka:Events:BootstrapServers"] },
        topic: "events-healthchecks",
        name: "kafka-events");
```

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Kafka)
