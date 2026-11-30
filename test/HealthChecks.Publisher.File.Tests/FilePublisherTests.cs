using System.Text.Json;
using Microsoft.Extensions.Hosting;
using IOFile = System.IO.File;

namespace HealthChecks.Publisher.File.Tests;

public class FilePublisherTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("healthchecks-publisher-file-");
    private string FilePath => Path.Join(_directory.FullName, "healthcheck");

    [Fact]
    public async Task Replaces_the_previous_report_without_leaving_stale_bytes()
    {
        using var provider = BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();
        await publisher.PublishAsync(Report(("long name from the first report", HealthStatus.Healthy)), CancellationToken.None);
        var oldTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        IOFile.SetLastWriteTimeUtc(FilePath, oldTime);

        await publisher.PublishAsync(Report(("new", HealthStatus.Healthy)), CancellationToken.None);

        using var document = JsonDocument.Parse(await IOFile.ReadAllTextAsync(FilePath, TestContext.Current.CancellationToken));
        document.RootElement.GetProperty("status").GetString().ShouldBe("Healthy");
        var check = document.RootElement.GetProperty("checks").EnumerateObject().ShouldHaveSingleItem();
        check.Name.ShouldBe("new");
        check.Value.GetString().ShouldBe("Healthy");
        IOFile.GetLastWriteTimeUtc(FilePath).ShouldBeGreaterThan(oldTime);
        _directory.GetFiles().ShouldHaveSingleItem().Name.ShouldBe("healthcheck");
    }

    [Theory]
    [InlineData(HealthStatus.Degraded)]
    [InlineData(HealthStatus.Unhealthy)]
    public async Task Deletes_the_file_and_recreates_it_on_recovery(HealthStatus failureStatus)
    {
        using var provider = BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();
        await publisher.PublishAsync(Report(("worker", HealthStatus.Healthy)), CancellationToken.None);
        IOFile.Exists(FilePath).ShouldBeTrue();

        await publisher.PublishAsync(Report(("worker", failureStatus)), CancellationToken.None);
        await publisher.PublishAsync(Report(("worker", failureStatus)), CancellationToken.None);
        IOFile.Exists(FilePath).ShouldBeFalse();

        await publisher.PublishAsync(Report(("worker", HealthStatus.Healthy)), CancellationToken.None);
        IOFile.Exists(FilePath).ShouldBeTrue();
    }

    [Fact]
    public async Task An_empty_report_does_not_create_a_file()
    {
        using var provider = BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();

        await publisher.PublishAsync(Report(), CancellationToken.None);

        IOFile.Exists(FilePath).ShouldBeFalse();
    }

    [Fact]
    public async Task An_unfiltered_publisher_uses_the_aggregate_report_status()
    {
        using var provider = BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();
        var healthy = Report(("worker", HealthStatus.Healthy));
        await publisher.PublishAsync(healthy, CancellationToken.None);

        await publisher.PublishAsync(new HealthReport(healthy.Entries, HealthStatus.Unhealthy, healthy.TotalDuration), CancellationToken.None);

        IOFile.Exists(FilePath).ShouldBeFalse();
    }

    [Fact]
    public async Task A_scoped_file_only_uses_complete_reports_for_its_selected_checks()
    {
        using var provider = BuildServiceProvider(options =>
        {
            options.HealthCheckNames.Add("Worker");
            options.HealthCheckNames.Add("Loop");
        });
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();

        await publisher.PublishAsync(Report(("worker", HealthStatus.Healthy)), CancellationToken.None);
        IOFile.Exists(FilePath).ShouldBeFalse();

        await publisher.PublishAsync(Report(
            ("worker", HealthStatus.Healthy),
            ("loop", HealthStatus.Healthy),
            ("database", HealthStatus.Unhealthy)), CancellationToken.None);

        var oldTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        IOFile.SetLastWriteTimeUtc(FilePath, oldTime);
        await publisher.PublishAsync(Report(("worker", HealthStatus.Unhealthy)), CancellationToken.None);
        await publisher.PublishAsync(Report(("database", HealthStatus.Healthy)), CancellationToken.None);
        IOFile.GetLastWriteTimeUtc(FilePath).ShouldBe(oldTime);
        using var document = JsonDocument.Parse(await IOFile.ReadAllTextAsync(FilePath, TestContext.Current.CancellationToken));
        document.RootElement.GetProperty("checks").EnumerateObject().Select(check => check.Name)
            .ShouldBe(["worker", "loop"], ignoreOrder: true);
    }

    [Fact]
    public async Task A_canceled_publish_leaves_the_previous_file_untouched()
    {
        using var provider = BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();
        await publisher.PublishAsync(Report(("worker", HealthStatus.Healthy)), CancellationToken.None);

        await Should.ThrowAsync<OperationCanceledException>(() => publisher.PublishAsync(
            Report(("worker", HealthStatus.Unhealthy)), new CancellationToken(canceled: true)));

        IOFile.Exists(FilePath).ShouldBeTrue();
    }

    [Fact]
    public async Task A_failed_replacement_surfaces_the_io_error_and_cleans_up_the_temporary_file()
    {
        Directory.CreateDirectory(FilePath);
        using var provider = BuildServiceProvider();
        var publisher = provider.GetRequiredService<IHealthCheckPublisher>();

        await Assert.ThrowsAnyAsync<IOException>(() => publisher.PublishAsync(
            Report(("worker", HealthStatus.Healthy)), CancellationToken.None));

        _directory.GetFiles().ShouldBeEmpty();
        Directory.Exists(FilePath).ShouldBeTrue();
    }

    [Fact]
    public async Task The_generic_host_publishes_state_changes_without_an_http_server()
    {
        var livePath = Path.Join(_directory.FullName, "live");
        var readiness = (int)HealthStatus.Healthy;
        var builder = Host.CreateApplicationBuilder();
        builder.Services.Configure<HealthCheckPublisherOptions>(options =>
        {
            options.Delay = TimeSpan.Zero;
            options.Period = TimeSpan.FromSeconds(1);
        });
        builder.Services.AddHealthChecks()
            .AddCheck("live", () => HealthCheckResult.Healthy())
            .AddCheck("ready", () => new HealthCheckResult((HealthStatus)Volatile.Read(ref readiness)))
            .AddFilePublisher(options =>
            {
                options.FilePath = livePath;
                options.HealthCheckNames.Add("live");
            })
            .AddFilePublisher(options =>
            {
                options.FilePath = FilePath;
                options.HealthCheckNames.Add("ready");
            });

        using var host = builder.Build();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await host.StartAsync(timeout.Token);

        await WaitForFileAsync(livePath, exists: true, timeout.Token);
        await WaitForFileAsync(FilePath, exists: true, timeout.Token);
        Volatile.Write(ref readiness, (int)HealthStatus.Unhealthy);
        await WaitForFileAsync(FilePath, exists: false, timeout.Token);
        IOFile.Exists(livePath).ShouldBeTrue();
        Volatile.Write(ref readiness, (int)HealthStatus.Healthy);
        await WaitForFileAsync(FilePath, exists: true, timeout.Token);

        await host.StopAsync(timeout.Token);
        var lastWrite = IOFile.GetLastWriteTimeUtc(FilePath);
        await Task.Delay(TimeSpan.FromSeconds(1.1), timeout.Token);
        IOFile.GetLastWriteTimeUtc(FilePath).ShouldBe(lastWrite);
    }

    public void Dispose() => _directory.Delete(recursive: true);

    private ServiceProvider BuildServiceProvider(Action<FileHealthCheckPublisherOptions>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddHealthChecks().AddFilePublisher(options =>
        {
            options.FilePath = FilePath;
            configure?.Invoke(options);
        });
        return services.BuildServiceProvider();
    }

    private static HealthReport Report(params (string Name, HealthStatus Status)[] checks) => new(
        checks.ToDictionary(check => check.Name, check => new HealthReportEntry(check.Status, null, TimeSpan.Zero, null, null)),
        TimeSpan.Zero);

    private static async Task WaitForFileAsync(string path, bool exists, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 100 && IOFile.Exists(path) != exists; attempt++)
        {
            await Task.Delay(50, cancellationToken);
        }

        IOFile.Exists(path).ShouldBe(exists);
    }
}
