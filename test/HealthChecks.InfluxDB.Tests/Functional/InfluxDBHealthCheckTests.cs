using System.Net;
using InfluxDB.Client;

namespace HealthChecks.InfluxDB.Tests.Functional;

public class influxdb_healthcheck_should
{
    [Theory]
    [InlineData(HealthStatus.Unhealthy)]
    [InlineData(HealthStatus.Degraded)]
    public async Task report_configured_failure_status_if_influxdb_ping_fails(HealthStatus failureStatus)
    {
        using var ready = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"status":"ready"}""", global::System.Text.Encoding.UTF8, "application/json")
        };
        using var unavailablePing = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        using var httpClient = new HttpClient(new UnavailablePingHandler(ready, unavailablePing));
        var options = new InfluxDBClientOptions("http://influxdb.test") { HttpClient = httpClient };
        using var client = new InfluxDBClient(options);
        using var check = new InfluxDBHealthCheck(client);
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration("influxdb", check, failureStatus, tags: null)
        };

        var result = await check.CheckHealthAsync(context, TestContext.Current.CancellationToken);

        result.Status.ShouldBe(failureStatus);
        result.Exception.ShouldBeNull();
        result.Description.ShouldNotBeNull().ShouldStartWith("Ping:False");
    }

    [Fact]
    public async Task be_healthy_if_influxdb_is_available()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services
                .AddHealthChecks()
                .AddInfluxDB("http://localhost:8086/?org=influxdata&bucket=dummy&latest=-72h", "ci_user", "password", "influxdb", tags: ["influxdb"]);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions()
                {
                    Predicate = r => r.Tags.Contains("influxdb")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(HealthStatus.Unhealthy, HttpStatusCode.ServiceUnavailable)]
    [InlineData(HealthStatus.Degraded, HttpStatusCode.OK)]
    public async Task report_configured_failure_status_if_influxdb_is_unavailable(HealthStatus failureStatus, HttpStatusCode expectedStatusCode)
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services
                    .AddHealthChecks()
                    .AddInfluxDB("http://localhost:8086/?org=influxdata&bucket=dummy&latest=-72h", "ci_user_unavailable", "password", "influxdb", failureStatus: failureStatus, tags: ["influxdb"]);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions()
                {
                    Predicate = r => r.Tags.Contains("influxdb")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(expectedStatusCode);
        string status = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        status.ShouldBe(failureStatus.ToString());
    }

    private sealed class UnavailablePingHandler(HttpResponseMessage ready, HttpResponseMessage unavailablePing) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(request.RequestUri?.AbsolutePath == "/ready" ? ready : unavailablePing);
        }
    }
}
