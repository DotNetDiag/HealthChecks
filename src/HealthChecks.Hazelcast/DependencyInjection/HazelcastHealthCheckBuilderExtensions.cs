using Hazelcast;
using HealthChecks.Hazelcast;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods to configure <see cref="HazelcastHealthCheck"/>.
/// </summary>
public static class HazelcastHealthCheckBuilderExtensions
{
    private const string NAME = "hazelcast";

    /// <summary>
    /// Adds a health check for an existing Hazelcast client.
    /// </summary>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/>.</param>
    /// <param name="clientFactory">An optional factory for an application-owned <see cref="IHazelcastClient"/>. The default resolves the client from dependency injection.</param>
    /// <param name="optionsFactory">An optional factory for the check options.</param>
    /// <param name="name">The unique health check name. The default is "hazelcast".</param>
    /// <param name="failureStatus">The status reported when the check fails.</param>
    /// <param name="tags">The tags used to filter health checks.</param>
    /// <param name="timeout">The health check timeout.</param>
    public static IHealthChecksBuilder AddHazelcast(
        this IHealthChecksBuilder builder,
        Func<IServiceProvider, IHazelcastClient>? clientFactory = default,
        Func<IServiceProvider, HazelcastHealthCheckOptions>? optionsFactory = default,
        string? name = default,
        HealthStatus? failureStatus = default,
        IEnumerable<string>? tags = default,
        TimeSpan? timeout = default)
    {
        return builder.Add(new HealthCheckRegistration(
            name ?? NAME,
            services => new HazelcastHealthCheck(
                clientFactory?.Invoke(services) ?? services.GetRequiredService<IHazelcastClient>(),
                optionsFactory?.Invoke(services)),
            failureStatus,
            tags,
            timeout));
    }
}
