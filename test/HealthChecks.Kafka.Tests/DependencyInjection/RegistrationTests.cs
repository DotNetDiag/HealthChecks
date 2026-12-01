using System.Reflection;
using Confluent.Kafka;
using NSubstitute;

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

    [Fact]
    public async Task Reuses_each_producer_across_concurrent_checks_and_disposes_it_once()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var services = new ServiceCollection();
        services.AddLogging();
        var primaryProducer = CreateProducer();
        var secondaryProducer = CreateProducer();
        int primaryCreations = 0;
        int secondaryCreations = 0;

        services.AddHealthChecks()
            .AddKafka(_ => CreateOptions("first-topic", () =>
            {
                Interlocked.Increment(ref primaryCreations);
                return primaryProducer;
            }), name: "first")
            .AddKafka(_ => CreateOptions("second-topic", () =>
            {
                Interlocked.Increment(ref secondaryCreations);
                return secondaryProducer;
            }), name: "second");

        using (var provider = services.BuildServiceProvider())
        {
            var healthChecks = provider.GetRequiredService<HealthCheckService>();
            var registrations = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;
            provider.GetRequiredService<KafkaHealthCheck>()
                .ShouldBeSameAs(registrations.Single(registration => registration.Name == "second").Factory(provider));

            const int concurrentChecks = 8;
            using var firstProbeReady = new Barrier(concurrentChecks);
            var reports = Enumerable.Range(0, concurrentChecks).Select(_ => Task.Factory.StartNew(async () =>
            {
                firstProbeReady.SignalAndWait(TimeSpan.FromSeconds(10), cancellationToken).ShouldBeTrue();
                return await healthChecks.CheckHealthAsync(cancellationToken);
            }, cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap()).ToArray();

            (await Task.WhenAll(reports)).ShouldAllBe(report => report.Status == HealthStatus.Healthy);
            (await healthChecks.CheckHealthAsync(cancellationToken)).Status.ShouldBe(HealthStatus.Healthy);
            primaryCreations.ShouldBe(1);
            secondaryCreations.ShouldBe(1);
            _ = primaryProducer.Received(concurrentChecks + 1).ProduceAsync("first-topic", Arg.Any<Message<string, string>>(), Arg.Any<CancellationToken>());
            _ = secondaryProducer.Received(concurrentChecks + 1).ProduceAsync("second-topic", Arg.Any<Message<string, string>>(), Arg.Any<CancellationToken>());
            _ = primaryProducer.DidNotReceive().ProduceAsync("second-topic", Arg.Any<Message<string, string>>(), Arg.Any<CancellationToken>());
            _ = secondaryProducer.DidNotReceive().ProduceAsync("first-topic", Arg.Any<Message<string, string>>(), Arg.Any<CancellationToken>());
        }

        primaryProducer.Received(1).Dispose();
        secondaryProducer.Received(1).Dispose();
    }

    private static IProducer<string, string> CreateProducer()
    {
        var producer = Substitute.For<IProducer<string, string>>();
        producer.ProduceAsync(Arg.Any<string>(), Arg.Any<Message<string, string>>(), Arg.Any<CancellationToken>())
            .Returns(new DeliveryResult<string, string> { Status = PersistenceStatus.Persisted });
        return producer;
    }

    private static KafkaHealthCheckOptions CreateOptions(string topic, Func<IProducer<string, string>> producerFactory)
    {
        var options = new KafkaHealthCheckOptions { Configuration = new ProducerConfig(), Topic = topic };
        // Release packages are strong-named, while the test assembly is unsigned.
        typeof(KafkaHealthCheckOptions).GetProperty("ProducerFactory", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(options, producerFactory);
        return options;
    }
}
