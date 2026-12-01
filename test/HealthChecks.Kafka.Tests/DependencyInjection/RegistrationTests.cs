using Confluent.Kafka;

namespace HealthChecks.Kafka.Tests.DependencyInjection;

public class kafka_registration_should
{
    [Fact]
    public void add_health_check_when_properly_configured()
    {
        var services = new ServiceCollection();
        services.AddHealthChecks()
            .AddKafka(new ProducerConfig());

        using var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>();

        var registration = options.Value.Registrations.First();
        var check = registration.Factory(serviceProvider);

        registration.Name.ShouldBe("kafka");
        check.ShouldBeOfType<KafkaHealthCheck>();
    }
    [Fact]
    public void add_named_health_check_when_properly_configured()
    {
        var services = new ServiceCollection();
        services.AddHealthChecks()
            .AddKafka(new ProducerConfig(), name: "my-kafka-group");

        using var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>();

        var registration = options.Value.Registrations.First();
        var check = registration.Factory(serviceProvider);

        registration.Name.ShouldBe("my-kafka-group");
        check.ShouldBeOfType<KafkaHealthCheck>();
    }

    [Fact]
    public void reuse_a_separate_check_for_each_named_registration()
    {
        var factoryCalls = 0;
        var services = new ServiceCollection();
        var factoryOptions = new KafkaHealthCheckOptions { Configuration = new ProducerConfig() };
        services.AddSingleton(factoryOptions);
        services.AddHealthChecks()
            .AddKafka(new ProducerConfig(), name: "primary")
            .AddKafka(_ => { }, name: "secondary")
            .AddKafka(sp =>
            {
                factoryCalls++;
                return sp.GetRequiredService<KafkaHealthCheckOptions>();
            }, name: "factory", failureStatus: HealthStatus.Degraded, tags: ["external"], timeout: TimeSpan.FromSeconds(3));

        using var serviceProvider = services.BuildServiceProvider();
        var registrations = serviceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations
            .ToDictionary(registration => registration.Name);
        var primary = registrations["primary"].Factory(serviceProvider);
        var secondary = registrations["secondary"].Factory(serviceProvider);
        var factory = registrations["factory"].Factory(serviceProvider);

        primary.ShouldNotBeSameAs(secondary);
        primary.ShouldNotBeSameAs(factory);
        secondary.ShouldNotBeSameAs(factory);
        registrations["primary"].Factory(serviceProvider).ShouldBeSameAs(primary);
        registrations["secondary"].Factory(serviceProvider).ShouldBeSameAs(secondary);
        registrations["factory"].Factory(serviceProvider).ShouldBeSameAs(factory);
        registrations["factory"].FailureStatus.ShouldBe(HealthStatus.Degraded);
        registrations["factory"].Tags.ShouldBe(["external"]);
        registrations["factory"].Timeout.ShouldBe(TimeSpan.FromSeconds(3));
        serviceProvider.GetRequiredService<KafkaHealthCheck>().ShouldBeSameAs(factory);
        factoryCalls.ShouldBe(1);
    }
}
