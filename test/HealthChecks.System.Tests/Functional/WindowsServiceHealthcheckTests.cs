using System.Net;
using System.ServiceProcess;
using HealthChecks.System.Tests.Seedwork;

namespace HealthChecks.System.Tests.Functional;

[Collection("execution")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1416:Validate platform compatibility", Justification = "Windows only")]
public class windows_service__healthcheck_should
{
    private const string WindowsUpdateServiceName = "wuauserv";

    [SkipOnPlatform(new[] { Platform.LINUX, Platform.OSX })]
    public async Task be_healthy_when_the_service_is_running()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                // Use the canonical service name because the display name is localized.
                services
                    .AddHealthChecks()
                    .AddWindowsServiceHealthCheck(WindowsUpdateServiceName, s => s.StartType == ServiceStartMode.Manual);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = _ => true
                });
            }));

        var server = host.GetTestServer();
        using var response = await server.CreateRequest("/health").GetAsync().ConfigureAwait(false);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [SkipOnPlatform(new[] { Platform.LINUX, Platform.OSX })]
    public async Task be_unhealthy_when_the_service_does_not_exist()
    {
        using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
            .ConfigureServices(services =>
            {
                services.AddHealthChecks()
                    .AddWindowsServiceHealthCheck("someservice", s => s.Status == ServiceControllerStatus.Running);
            })
            .Configure(app =>
            {
                app.UseHealthChecks("/health", new HealthCheckOptions
                {
                    Predicate = _ => true
                });
            }));

        var server = host.GetTestServer();
        using var response = await server.CreateRequest("/health").GetAsync().ConfigureAwait(false);
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [SkipOnPlatform(new[] { Platform.WINDOWS })]
    public void throw_exception_when_registering_it_in_a_no_windows_system()
    {
        var exception = Should.Throw<PlatformNotSupportedException>(() =>
        {
            using var host = TestHostHelper.Build(webHostBuilder => webHostBuilder
                .ConfigureServices(services =>
                {
                    services.AddHealthChecks()
                        .AddWindowsServiceHealthCheck("dotnet", s => s.Status == ServiceControllerStatus.Running);
                })
                .Configure(app =>
                {
                    app.UseHealthChecks("/health", new HealthCheckOptions
                    {
                        Predicate = _ => true
                    });
                }));
        });

        exception.Message.ShouldBe("WindowsServiceHealthCheck can only be registered in Windows Systems");
    }
}
