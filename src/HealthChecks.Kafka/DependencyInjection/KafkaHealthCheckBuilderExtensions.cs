using Confluent.Kafka;
using HealthChecks.Kafka;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods to configure <see cref="KafkaHealthCheck"/>.
/// </summary>
public static class KafkaHealthCheckBuilderExtensions
{
    private const string NAME = "kafka";
    internal const string DEFAULT_TOPIC = "healthchecks-topic";

    /// <summary>
    /// Add a health check for Kafka cluster.
    /// </summary>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/>.</param>
    /// <param name="config">The Kafka connection configuration parameters to be used.</param>
    /// <param name="topic">The topic name to produce Kafka messages on.</param>
    /// <param name="name">The health check name. Optional. If <c>null</c> the type name 'kafka' will be used for the name.</param>
    /// <param name="failureStatus">
    /// The <see cref="HealthStatus"/> that should be reported when the health check fails. Optional. If <c>null</c> then
    /// the default status of <see cref="HealthStatus.Unhealthy"/> will be reported.
    /// </param>
    /// <param name="tags">A list of tags that can be used to filter sets of health checks. Optional.</param>
    /// <param name="timeout">An optional <see cref="TimeSpan"/> representing the timeout of the check.</param>
    /// <returns>The specified <paramref name="builder"/>.</returns>
    public static IHealthChecksBuilder AddKafka(
        this IHealthChecksBuilder builder,
        ProducerConfig config,
        string topic = DEFAULT_TOPIC,
        string? name = default,
        HealthStatus? failureStatus = default,
        IEnumerable<string>? tags = default,
        TimeSpan? timeout = default)
    {
        return builder.AddKafka(
            _ => new KafkaHealthCheckOptions { Configuration = config, Topic = topic },
            name, failureStatus, tags, timeout);
    }

    /// <summary>
    /// Add a health check for Kafka cluster.
    /// </summary>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/>.</param>
    /// <param name="setup">The action to configure the Kafka connection configuration parameters to be used.</param>
    /// <param name="topic">The topic name to produce Kafka messages on.</param>
    /// <param name="name">The health check name. Optional. If <c>null</c> the type name 'kafka' will be used for the name.</param>
    /// <param name="failureStatus">
    /// The <see cref="HealthStatus"/> that should be reported when the health check fails. Optional. If <c>null</c> then
    /// the default status of <see cref="HealthStatus.Unhealthy"/> will be reported.
    /// </param>
    /// <param name="tags">A list of tags that can be used to filter sets of health checks. Optional.</param>
    /// <param name="timeout">An optional <see cref="TimeSpan"/> representing the timeout of the check.</param>
    /// <returns>The specified <paramref name="builder"/>.</returns>
    public static IHealthChecksBuilder AddKafka(
        this IHealthChecksBuilder builder,
        Action<ProducerConfig> setup,
        string topic = DEFAULT_TOPIC,
        string? name = default,
        HealthStatus? failureStatus = default,
        IEnumerable<string>? tags = default,
        TimeSpan? timeout = default)
    {
        return builder.AddKafka(_ =>
        {
            var config = new ProducerConfig();
            setup?.Invoke(config);
            return new KafkaHealthCheckOptions { Configuration = config, Topic = topic };
        }, name, failureStatus, tags, timeout);
    }

    /// <summary>
    /// Add a health check for Kafka cluster.
    /// </summary>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/>.</param>
    /// <param name="options">Options to configure Kafka health check.</param>
    /// <param name="name">The health check name. Optional. If <c>null</c> the type name 'kafka' will be used for the name.</param>
    /// <param name="failureStatus">
    /// The <see cref="HealthStatus"/> that should be reported when the health check fails. Optional. If <c>null</c> then
    /// the default status of <see cref="HealthStatus.Unhealthy"/> will be reported.
    /// </param>
    /// <param name="tags">A list of tags that can be used to filter sets of health checks. Optional.</param>
    /// <param name="timeout">An optional <see cref="TimeSpan"/> representing the timeout of the check.</param>
    /// <returns>The specified <paramref name="builder"/>.</returns>
    public static IHealthChecksBuilder AddKafka(
        this IHealthChecksBuilder builder,
        KafkaHealthCheckOptions options,
        string? name = default,
        HealthStatus? failureStatus = default,
        IEnumerable<string>? tags = default,
        TimeSpan? timeout = default)
    {
        return builder.AddKafka(_ => options, name, failureStatus, tags, timeout);
    }

    /// <summary>
    /// Add a health check for a Kafka cluster using options resolved from dependency injection.
    /// </summary>
    /// <param name="builder">The <see cref="IHealthChecksBuilder"/>.</param>
    /// <param name="optionsFactory">A factory called once per service provider to configure this check.</param>
    /// <param name="name">The health check name. The default is "kafka".</param>
    /// <param name="failureStatus">The status to report when the health check fails.</param>
    /// <param name="tags">Tags used to filter health checks.</param>
    /// <param name="timeout">The timeout for each execution of the health check.</param>
    /// <returns>The specified <paramref name="builder"/>.</returns>
    public static IHealthChecksBuilder AddKafka(
        this IHealthChecksBuilder builder,
        Func<IServiceProvider, KafkaHealthCheckOptions> optionsFactory,
        string? name = default,
        HealthStatus? failureStatus = default,
        IEnumerable<string>? tags = default,
        TimeSpan? timeout = default)
    {
        Guard.ThrowIfNull(builder);
        Guard.ThrowIfNull(optionsFactory);

        var serviceKey = new object();
        builder.Services.AddKeyedSingleton(serviceKey, (sp, _) => new KafkaHealthCheck(optionsFactory(sp)));

        // Preserve direct resolution of KafkaHealthCheck for callers that already use it.
        builder.Services.AddSingleton(sp => sp.GetRequiredKeyedService<KafkaHealthCheck>(serviceKey));

        return builder.Add(new HealthCheckRegistration(
            name ?? NAME,
            sp => sp.GetRequiredKeyedService<KafkaHealthCheck>(serviceKey),
            failureStatus,
            tags,
            timeout));
    }
}
