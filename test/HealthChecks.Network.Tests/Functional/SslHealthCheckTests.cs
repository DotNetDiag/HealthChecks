using System.Net;
using System.Net.Sockets;

namespace HealthChecks.Network.Tests.Functional;

public class ssl_healthcheck_should
{
    //Use https://badssl.com web site, witch provide samples certificates with various states and types
    private const string _validHost256 = "sha256.badssl.com";
    private const string _validHost384 = "sha384.badssl.com";
    private const string _validHost512 = "sha512.badssl.com";
    private const string _httpHost = "http.badssl.com";
    private const string _revokedHost = "revoked.badssl.com";
    private const string _expiredHost = "expired.badssl.com";

    [Fact]
    public async Task be_healthy_if_ssl_is_valid()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                .AddSslHealthCheck(options =>
                {
                    options.AddHost(_validHost256);
                    options.AddHost(_validHost384);
                    options.AddHost(_validHost512);
                }, tags: ["ssl"]);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("ssl")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task be_unhealthy_if_ssl_is_not_present()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                .AddSslHealthCheck(options => options.AddHost(_httpHost, 80), tags: ["ssl"]);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("ssl")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task be_unhealthy_if_ssl_is_not_valid()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                .AddSslHealthCheck(options => options.AddHost(_revokedHost), tags: ["ssl"]);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("ssl")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task be_unhealthy_if_ssl_is_expired()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                .AddSslHealthCheck(options => options.AddHost(_expiredHost), tags: ["ssl"]);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("ssl")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task be_degraded_if_ssl_daysbefore()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                .AddSslHealthCheck(options => options.AddHost(_validHost256, checkLeftDays: 1095), tags: ["ssl"]);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("ssl")
                });
            }));

        var server = host.GetTestServer();

        using var response = await server.CreateRequest("/health").GetAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        var resultAsString = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        resultAsString.ShouldContain(HealthStatus.Unhealthy.ToString());
    }

    [Fact]
    public async Task respect_configured_timeout_and_throw_operation_cancelled_exception()
    {
        var options = new SslHealthCheckOptions();
        options.AddHost("invalid", 5555);

        var sslHealthCheck = new SslHealthCheck(options);

        var result = await sslHealthCheck.CheckHealthAsync(new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(
                "ssl",
                instance: sslHealthCheck,
                failureStatus: HealthStatus.Degraded,
                null,
                timeout: null)
        }, new CancellationTokenSource(TimeSpan.FromSeconds(2)).Token);

        result.Exception.ShouldBeOfType<OperationCanceledException>();
    }

    [Fact]
    public async Task cancel_during_stalled_tls_handshake()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var options = new SslHealthCheckOptions();
        options.AddHost(IPAddress.Loopback.ToString(), port);
        var sslHealthCheck = new SslHealthCheck(options);
        using var cancellation = new CancellationTokenSource();
        using var testTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var check = sslHealthCheck.CheckHealthAsync(new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(
                "ssl",
                instance: sslHealthCheck,
                failureStatus: HealthStatus.Degraded,
                null,
                timeout: null)
        }, cancellation.Token);
        using var connection = await listener.AcceptTcpClientAsync(testTimeout.Token);
        var clientHello = new byte[1];
        var bytesRead = await connection.GetStream().ReadAsync(clientHello, testTimeout.Token);
        bytesRead.ShouldBe(1);

        cancellation.Cancel();
        var result = await check.WaitAsync(testTimeout.Token);

        result.Exception.ShouldBeOfType<OperationCanceledException>();
    }
}
