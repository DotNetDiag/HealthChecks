using System.Net;

namespace HealthChecks.System.Tests.Functional;

public class process_healthcheck_should
{
    [Fact]
    public async Task be_healthy_when_the_process_exists_and_is_running()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                    .AddProcessHealthCheck("dotnet", p =>
                    {
                        var proc = p.First();
                        return !proc.HasExited && proc.Responding;
                    });
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => true
                });
            }));

        var server = host.GetTestServer();
        using var response = await server.CreateRequest("/health").GetAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task be_unhealthy_when_the_process_is_not_running()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                    .AddProcessHealthCheck("notexist", p => p?.Any() ?? false);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => true
                });
            }));

        var server = host.GetTestServer();
        using var response = await server.CreateRequest("/health").GetAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Theory]
    [InlineData(HealthStatus.Unhealthy, HttpStatusCode.ServiceUnavailable)]
    [InlineData(HealthStatus.Degraded, HttpStatusCode.OK)]
    public async Task report_configured_failure_status_when_the_predicate_throws_exception(HealthStatus failureStatus, HttpStatusCode expectedStatusCode)
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                    .AddProcessHealthCheck("someproc", _ => throw new InvalidOperationException(), failureStatus: failureStatus);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => true
                });
            }));

        var server = host.GetTestServer();
        using var response = await server.CreateRequest("/health").GetAsync();
        response.StatusCode.ShouldBe(expectedStatusCode);
        string status = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        status.ShouldBe(failureStatus.ToString());
    }
}
