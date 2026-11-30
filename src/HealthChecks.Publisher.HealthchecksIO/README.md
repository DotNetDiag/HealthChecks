# DotNetDiag.HealthChecks.Publisher.HealthchecksIO

Send periodic ASP.NET Core health reports to [Healthchecks.io](https://healthchecks.io/) or a [self-hosted Healthchecks instance](https://healthchecks.io/docs/self_hosted/). The destination can alert when a report signals failure or when heartbeats stop arriving.

## Get started

Create a Check in Healthchecks and copy its success Ping URL into your application's secret configuration as `HealthchecksIo__PingUrl`. Set the Check's period to match your publishing cadence and give it a grace time that accommodates expected startup and network delays. For a one-minute publish period, start with a two-minute grace time.

```shell
dotnet add package DotNetDiag.HealthChecks.Publisher.HealthchecksIO
```

Register the publisher alongside the health checks you want to report.

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
var pingUrl = new Uri(builder.Configuration["HealthchecksIo:PingUrl"]
    ?? throw new InvalidOperationException("Configure the Healthchecks.io Ping URL."));

builder.Services.Configure<HealthCheckPublisherOptions>(options =>
{
    options.Period = TimeSpan.FromMinutes(1);
});

builder.Services.AddHealthChecks()
    .AddCheck("worker", () => HealthCheckResult.Healthy())
    .AddHealthchecksIoPublisher(pingUrl, options =>
    {
        options.Name = "worker";
        options.HealthCheckNames.Add("worker");
    });

var app = builder.Build();
app.Run();
```

Replace the sample check with your worker's actual health check. A Worker Service can make the same registration on its existing host created with `Host.CreateApplicationBuilder(args)`. The framework publishes reports on its schedule, including when the host has no HTTP health endpoint.

## Choose what to publish

| Option | Behavior |
| --- | --- |
| `Name` | Non-secret label included in delivery warnings. Defaults to `Healthchecks.io`. |
| `HealthCheckNames` | Uses the aggregate status when empty. Otherwise uses the worst status of the named checks, with case-insensitive matching. |
| `TreatDegradedAsFailure` | Defaults to `true`. Set to `false` to send a success ping for `Degraded`. `Unhealthy` always sends a failure ping. |

Empty reports and reports missing a selected check skip that destination for the current cycle. Use the aggregate status when the host publishes a single group of checks. When checks have different schedules, select checks with the same schedule for each destination so that they appear in the same report. Include every selected check in the host's `HealthCheckPublisherOptions.Predicate` if you configure it. Call `AddHealthchecksIoPublisher` once per destination. Use a distinct Ping URL for each instance that needs its own missing-heartbeat alert.

Healthy reports send a bodyless `POST` to the configured Ping URL. Failing reports append `/fail` to its path and preserve its query string. Both UUID and project-key/slug Ping URLs work. The publisher requires a successful HTTP status and an `OK` response body. It uses a five-second HTTP timeout and logs a warning when the service does not acknowledge a ping. The next publishing cycle evaluates a fresh report. For the hosted service, keep the total across all senders at five or fewer pings per minute per Check. [Pinging API](https://healthchecks.io/docs/http_api/)

Use HTTPS and keep the full Ping URL in secret configuration. The publisher disables the HTTP client's default factory logging and redirects. Redact Ping URLs in any additional HTTP tracing and proxy logs. The publisher sends only the signal, without the health report descriptions, exceptions, or data.

For a scheduled job that needs start times and execution duration, send its signals where the job starts and finishes. [Monitoring cron jobs](https://healthchecks.io/docs/monitoring_cron_jobs/) · [Measuring script run time](https://healthchecks.io/docs/measuring_script_run_time/)
