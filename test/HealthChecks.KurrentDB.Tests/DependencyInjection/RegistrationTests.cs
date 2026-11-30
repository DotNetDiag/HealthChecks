namespace HealthChecks.KurrentDB.Tests.DependencyInjection;

public class kurrentdb_registration_should
{
    [Fact]
    public void add_health_check_when_properly_configured()
    {
        var services = new ServiceCollection();
        services.AddHealthChecks()
            .AddKurrentDB("kurrentdb://localhost:2113?tls=false");

        using var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>();

        var registration = options.Value.Registrations.First();
        var check = registration.Factory(serviceProvider);

        registration.Name.ShouldBe("kurrentdb");
        check.ShouldBeOfType<KurrentDBHealthCheck>();
    }

    [Fact]
    public void add_health_check_when_properly_configured_using_service_provider_overload()
    {
        var services = new ServiceCollection();
        services.AddHealthChecks()
            .AddKurrentDB(sp => "kurrentdb://localhost:2113?tls=false");

        using var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>();

        var registration = options.Value.Registrations.First();
        var check = registration.Factory(serviceProvider);

        registration.Name.ShouldBe("kurrentdb");
        check.ShouldBeOfType<KurrentDBHealthCheck>();
    }

    [Fact]
    public void add_named_health_check_when_properly_configured()
    {
        var services = new ServiceCollection();
        services.AddHealthChecks()
            .AddKurrentDB("kurrentdb://localhost:2113?tls=false", name: "my-group");

        using var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<HealthCheckServiceOptions>>();

        var registration = options.Value.Registrations.First();
        var check = registration.Factory(serviceProvider);

        registration.Name.ShouldBe("my-group");
        check.ShouldBeOfType<KurrentDBHealthCheck>();
    }
}
