using HealthChecks.Publisher.File;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.DependencyInjection;

public static class FileHealthCheckBuilderExtensions
{
    /// <summary>Adds a publisher that writes healthy reports to a file and removes it on degraded or unhealthy reports.</summary>
    /// <param name="builder">The health checks builder.</param>
    /// <param name="setup">An optional delegate to configure the file path and check names.</param>
    /// <returns>The specified <paramref name="builder"/>.</returns>
    public static IHealthChecksBuilder AddFilePublisher(this IHealthChecksBuilder builder, Action<FileHealthCheckPublisherOptions>? setup = null)
    {
        var options = new FileHealthCheckPublisherOptions();
        setup?.Invoke(options);

        builder.Services.AddSingleton<IHealthCheckPublisher>(new FileHealthCheckPublisher(options));

        return builder;
    }
}
