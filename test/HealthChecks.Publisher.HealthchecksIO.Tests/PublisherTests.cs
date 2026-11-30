using System.Net;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HealthChecks.Publisher.HealthchecksIO.Tests;

public class PublisherTests
{
    private const string CLIENT_NAME = "HealthChecks.Publisher.HealthchecksIO";
    private const string DESTINATION = "https://monitor.example.net/ping/project-secret/worker?create=0";
    private const string FAILURE_DESTINATION = "https://monitor.example.net/ping/project-secret/worker/fail?create=0";
    private const string UUID_DESTINATION = "https://hc-ping.com/00000000-0000-0000-0000-000000000001";

    [Theory]
    [InlineData(HealthStatus.Healthy, true, DESTINATION)]
    [InlineData(HealthStatus.Degraded, true, FAILURE_DESTINATION)]
    [InlineData(HealthStatus.Degraded, false, DESTINATION)]
    [InlineData(HealthStatus.Unhealthy, false, FAILURE_DESTINATION)]
    [InlineData(HealthStatus.Unhealthy, true, FAILURE_DESTINATION)]
    public async Task Sends_a_bodyless_post_for_the_report_status(HealthStatus status, bool treatDegradedAsFailure, string expectedUrl)
    {
        var handler = new PingHandler(HttpStatusCode.OK, "OK");
        var services = new ServiceCollection();
        services.AddHealthChecks().AddHealthchecksIoPublisher(new Uri(DESTINATION), options =>
        {
            options.TreatDegradedAsFailure = treatDegradedAsFailure;
        });
        UseHandler(services, handler);
        await using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IHealthCheckPublisher>()
            .PublishAsync(CreateReport(("worker", status)), CancellationToken.None);

        handler.Requests.ShouldHaveSingleItem().ShouldBe((HttpMethod.Post, new Uri(expectedUrl), true));
    }

    [Fact]
    public async Task Uses_the_configured_selection_and_skips_incomplete_or_empty_reports()
    {
        var handler = new PingHandler(HttpStatusCode.OK, "OK");
        var services = new ServiceCollection();
        ICollection<string>? configuredNames = null;
        services.AddHealthChecks().AddHealthchecksIoPublisher(new Uri(DESTINATION), options =>
        {
            options.HealthCheckNames.Add("worker");
            options.HealthCheckNames.Add("database");
            options.HealthCheckNames.Add("Database");
            configuredNames = options.HealthCheckNames;
        });
        configuredNames!.Add("added-after-registration");
        UseHandler(services, handler);
        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();
        var cancellationToken = CancellationToken.None;

        await publisher.PublishAsync(CreateReport(), cancellationToken);
        await publisher.PublishAsync(CreateReport(("worker", HealthStatus.Healthy)), cancellationToken);
        await publisher.PublishAsync(CreateReport(("Worker", HealthStatus.Healthy), ("WORKER", HealthStatus.Healthy)), cancellationToken);
        handler.Requests.ShouldBeEmpty();

        await publisher.PublishAsync(CreateReport(
            ("Worker", HealthStatus.Healthy), ("database", HealthStatus.Healthy), ("unselected", HealthStatus.Unhealthy)), cancellationToken);
        await publisher.PublishAsync(CreateReport(
            ("Worker", HealthStatus.Healthy), ("database", HealthStatus.Unhealthy)), cancellationToken);

        handler.Requests.Select(request => request.Url).ShouldBe([new Uri(DESTINATION), new Uri(FAILURE_DESTINATION)]);
    }

    [Fact]
    public async Task Two_destinations_use_their_own_check_selection()
    {
        var handler = new PingHandler(HttpStatusCode.OK, "OK");
        var services = new ServiceCollection();
        services.AddHealthChecks()
            .AddHealthchecksIoPublisher(new Uri(DESTINATION), options => options.HealthCheckNames.Add("worker"))
            .AddHealthchecksIoPublisher(new Uri(UUID_DESTINATION), options => options.HealthCheckNames.Add("database"));
        UseHandler(services, handler);
        await using var provider = services.BuildServiceProvider();
        var report = CreateReport(("worker", HealthStatus.Unhealthy), ("database", HealthStatus.Healthy));

        foreach (var publisher in provider.GetServices<IHealthCheckPublisher>())
        {
            await publisher.PublishAsync(report, CancellationToken.None);
        }

        handler.Requests.Select(request => request.Url).ShouldBe([new Uri(FAILURE_DESTINATION), new Uri(UUID_DESTINATION)]);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "OK\n", false)]
    [InlineData(HttpStatusCode.Created, "OK", false)]
    [InlineData(HttpStatusCode.OK, "not found project-secret", true)]
    [InlineData(HttpStatusCode.OK, "rate limited project-secret", true)]
    [InlineData(HttpStatusCode.OK, "", true)]
    [InlineData(HttpStatusCode.Redirect, "OK", true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "project-secret", true)]
    public async Task Requires_server_acknowledgment_and_logs_only_safe_details(HttpStatusCode status, string body, bool expectWarning)
    {
        using var logProvider = new TestLoggerProvider();
        var handler = new PingHandler(status, body);
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(logProvider));
        services.AddHealthChecks().AddHealthchecksIoPublisher(new Uri(DESTINATION), options => options.Name = "primary-worker");
        UseHandler(services, handler);
        await using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IHealthCheckPublisher>()
            .PublishAsync(CreateReport(("worker", HealthStatus.Healthy)), CancellationToken.None);

        var warnings = logProvider.GetLogger(CLIENT_NAME + ".HealthchecksIoPublisher")?.EventLog;
        if (expectWarning)
        {
            var warning = warnings!.ShouldHaveSingleItem().Item2;
            warning.ShouldContain("primary-worker");
            warning.ShouldNotContain("project-secret");
        }
        else
        {
            warnings!.ShouldBeEmpty();
        }

        logProvider.GetLogger($"System.Net.Http.HttpClient.{CLIENT_NAME}.LogicalHandler").ShouldBeNull();
        logProvider.GetLogger($"System.Net.Http.HttpClient.{CLIENT_NAME}.ClientHandler").ShouldBeNull();
    }

    [Fact]
    public async Task Logs_a_transport_error_without_the_exception_text_and_recovers_on_the_next_report()
    {
        using var logProvider = new TestLoggerProvider();
        var handler = new PingHandler(HttpStatusCode.OK, "OK") { Error = new HttpRequestException(DESTINATION) };
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(logProvider));
        services.AddHealthChecks().AddHealthchecksIoPublisher(new Uri(DESTINATION));
        UseHandler(services, handler);
        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();
        var report = CreateReport(("worker", HealthStatus.Healthy));

        await publisher.PublishAsync(report, CancellationToken.None);
        handler.Error = null;
        await publisher.PublishAsync(report, CancellationToken.None);

        handler.Requests.Count.ShouldBe(2);
        var warning = logProvider.GetLogger(CLIENT_NAME + ".HealthchecksIoPublisher")!.EventLog.ShouldHaveSingleItem().Item2;
        warning.ShouldContain("HTTP request failed");
        warning.ShouldNotContain("project-secret");
    }

    [Fact]
    public async Task Honors_host_cancellation()
    {
        var handler = new PingHandler(HttpStatusCode.OK, "OK");
        var services = new ServiceCollection();
        services.AddHealthChecks().AddHealthchecksIoPublisher(new Uri(DESTINATION));
        UseHandler(services, handler);
        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();

        await Should.ThrowAsync<OperationCanceledException>(() =>
            publisher.PublishAsync(CreateReport(("worker", HealthStatus.Healthy)), new CancellationToken(canceled: true)));

        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Generic_host_publishes_without_an_http_endpoint()
    {
        var handler = new PingHandler(HttpStatusCode.OK, "OK");
        var builder = Host.CreateApplicationBuilder();
        builder.Services.Configure<HealthCheckPublisherOptions>(options => options.Delay = TimeSpan.Zero);
        builder.Services.AddHealthChecks()
            .AddCheck("worker", () => HealthCheckResult.Healthy())
            .AddHealthchecksIoPublisher(new Uri(UUID_DESTINATION));
        UseHandler(builder.Services, handler);
        using var host = builder.Build();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await host.StartAsync(timeout.Token);
        try
        {
            var request = await handler.FirstRequest.Task.WaitAsync(timeout.Token);
            request.ShouldBe((HttpMethod.Post, new Uri(UUID_DESTINATION), true));
        }
        finally
        {
            using var stopTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await host.StopAsync(stopTimeout.Token);
        }
    }



    private static void UseHandler(IServiceCollection services, PingHandler handler) =>
        services.AddHttpClient(CLIENT_NAME).ConfigurePrimaryHttpMessageHandler(() => handler);

    private static HealthReport CreateReport(params (string Name, HealthStatus Status)[] entries)
    {
        var results = entries.ToDictionary(
            entry => entry.Name,
            entry => new HealthReportEntry(entry.Status, "service-internal-details", TimeSpan.Zero, null, null),
            StringComparer.Ordinal);
        return new HealthReport(results, TimeSpan.Zero);
    }

    private sealed class PingHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public Exception? Error { get; set; }
        public List<(HttpMethod Method, Uri Url, bool EmptyContent)> Requests { get; } = new();
        public TaskCompletionSource<(HttpMethod Method, Uri Url, bool EmptyContent)> FirstRequest { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var recorded = (request.Method, request.RequestUri!, request.Content is null);
            Requests.Add(recorded);
            FirstRequest.TrySetResult(recorded);
            return Error is null
                ? Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) })
                : Task.FromException<HttpResponseMessage>(Error);
        }
    }
}
