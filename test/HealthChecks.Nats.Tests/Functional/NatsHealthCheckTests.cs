using System.Net;
using NATS.Client.Core;
using NATS.Client.Hosting;
using NSubstitute;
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
        string status = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        status.ShouldBe(failureStatus.ToString());
    }

    [Theory]
    [InlineData(HealthStatus.Unhealthy)]
    [InlineData(HealthStatus.Degraded)]
    public async Task report_configured_failure_when_an_established_connection_cannot_ping(HealthStatus failureStatus)
    {
        var connection = Substitute.For<INatsConnection>();
        var failure = new InvalidOperationException("The connection did not answer the protocol ping.");
        connection.ConnectAsync().Returns(ValueTask.CompletedTask);
        connection.PingAsync(Arg.Any<CancellationToken>()).Returns(ValueTask.FromException<TimeSpan>(failure));
        await connection.ConnectAsync();

        var check = new NatsHealthCheck(connection);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration("nats", check, failureStatus, tags: null)
        };
        var cancellationToken = TestContext.Current.CancellationToken;

        var result = await check.CheckHealthAsync(context, cancellationToken);

        result.Status.ShouldBe(failureStatus);
        result.Exception.ShouldBeSameAs(failure);
        await connection.Received(1).PingAsync(cancellationToken);
    }

    [Fact]
    public async Task observe_cancellation_before_sending_a_ping()
    {
        await using var connection = new NatsConnection();
        var check = new NatsHealthCheck(connection);

        await Should.ThrowAsync<OperationCanceledException>(() => check.CheckHealthAsync(new HealthCheckContext(), new CancellationToken(canceled: true)));
    }
}
