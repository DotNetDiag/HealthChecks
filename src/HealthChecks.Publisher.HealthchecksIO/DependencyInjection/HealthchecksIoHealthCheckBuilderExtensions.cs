using HealthChecks.Publisher.HealthchecksIO;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers health report publishers for Healthchecks.io.</summary>
public static class HealthchecksIoHealthCheckBuilderExtensions
{
    /// <summary>Adds a Healthchecks.io destination for periodic health reports.</summary>
    /// <param name="builder">The health checks builder.</param>
    /// <param name="pingUrl">The full success Ping URL of a Healthchecks.io or self-hosted check.</param>
    /// <param name="setup">An optional delegate to configure the destination.</param>
    /// <returns>The specified <paramref name="builder"/>.</returns>
    public static IHealthChecksBuilder AddHealthchecksIoPublisher(
        this IHealthChecksBuilder builder,
        Uri pingUrl,
        Action<HealthchecksIoPublisherOptions>? setup = null)
    {
        if (builder is null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        if (pingUrl is null)
        {
            throw new ArgumentNullException(nameof(pingUrl));
        }

        if (!pingUrl.IsAbsoluteUri || (pingUrl.Scheme != Uri.UriSchemeHttps && pingUrl.Scheme != Uri.UriSchemeHttp)
            || pingUrl.AbsolutePath.TrimEnd('/').Length == 0 || pingUrl.Fragment.Length != 0 || pingUrl.UserInfo.Length != 0)
        {
            throw new ArgumentException("Specify an absolute HTTP or HTTPS Ping URL with a check path and without user information or a fragment.", nameof(pingUrl));
        }

        var options = new HealthchecksIoPublisherOptions();
        setup?.Invoke(options);

        if (string.IsNullOrWhiteSpace(options.Name) || options.HealthCheckNames.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("The destination name and health check names must be nonblank.", nameof(setup));
        }

        string name = options.Name;
        var healthCheckNames = new HashSet<string>(options.HealthCheckNames, StringComparer.OrdinalIgnoreCase);
        bool treatDegradedAsFailure = options.TreatDegradedAsFailure;

        builder.Services.AddHttpClient(HealthchecksIoPublisher.HTTP_CLIENT_NAME, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(5);
                client.MaxResponseContentBufferSize = 4096;
            })
            .ConfigurePrimaryHttpMessageHandler((handler, _) =>
            {
                if (handler is HttpClientHandler httpHandler)
                {
                    httpHandler.AllowAutoRedirect = false;
                    httpHandler.UseCookies = false;
                }
#if NET8_0_OR_GREATER
                else if (handler is SocketsHttpHandler socketsHandler)
                {
                    socketsHandler.AllowAutoRedirect = false;
                    socketsHandler.UseCookies = false;
                }
#endif
            })
            .RemoveAllLoggers();

        builder.Services.AddSingleton<IHealthCheckPublisher>(services => new HealthchecksIoPublisher(
            services.GetRequiredService<IHttpClientFactory>(),
            services.GetRequiredService<ILogger<HealthchecksIoPublisher>>(),
            pingUrl,
            name,
            healthCheckNames,
            treatDegradedAsFailure));

        return builder;
    }
}
