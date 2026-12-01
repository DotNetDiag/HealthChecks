using System.Net;
using NATS.Client.Core;
using NATS.Client.Hosting;
using static HealthChecks.Nats.Tests.Defines;

namespace HealthChecks.Nats.Tests.Functional;

public class nats_healthcheck_should
{
    [Fact]
    public async Task be_healthy_when_nats_is_available_using_client_factory()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                var options = NatsOpts.Default with
                {
                    Url = DefaultLocalConnectionString,
                };
                var natsConnection = new NatsConnection(options);

                services
                    .AddHealthChecks()
                    .AddNats(
                        clientFactory: sp => natsConnection, tags: new string[] { "nats" });
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("nats")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task be_healthy_when_nats_is_available_using_singleton()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                var options = NatsOpts.Default with
                {
                    Url = DefaultLocalConnectionString,
                };

                services
                    .AddSingleton<INatsConnection>(new NatsConnection(options))
                    .AddHealthChecks()
                    .AddNats(tags: new string[] { "nats" });
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("nats")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(HealthStatus.Unhealthy, HttpStatusCode.ServiceUnavailable)]
    [InlineData(HealthStatus.Degraded, HttpStatusCode.OK)]
    public async Task report_configured_failure_status_when_nats_is_unavailable(HealthStatus failureStatus, HttpStatusCode expectedStatusCode)
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services
                    .AddHealthChecks()
                    .AddNats(
                        clientFactory: sp =>
                        {
                            var options = NatsOpts.Default with
                            {
                                Url = ConnectionStringDoesNotExistOrStopped,
                                ConnectTimeout = TimeSpan.FromSeconds(1),
                            };
                            return new NatsConnection(options);
                        }, failureStatus: failureStatus, tags: new string[] { "nats" }, timeout: TimeSpan.FromSeconds(3));
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("nats")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(expectedStatusCode);
    }

    [Fact]
    public async Task observe_cancellation_before_sending_a_ping()
    {
        await using var connection = new NatsConnection();
        var check = new NatsHealthCheck(connection);

        await Should.ThrowAsync<OperationCanceledException>(() => check.CheckHealthAsync(new HealthCheckContext(), new CancellationToken(canceled: true)));
    }
}
