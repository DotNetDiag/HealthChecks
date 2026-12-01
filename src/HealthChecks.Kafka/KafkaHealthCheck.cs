using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthChecks.Kafka;

/// <summary>
/// A health check for Kafka cluster.
/// </summary>
public class KafkaHealthCheck : IHealthCheck, IDisposable
{
    private readonly KafkaHealthCheckOptions _options;
    private readonly object _producerLock = new();
    private IProducer<string, string>? _producer;
    private bool _disposed;

    public KafkaHealthCheck(KafkaHealthCheckOptions options)
    {
        Guard.ThrowIfNull(options.Configuration);
        _options = options;
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var producer = GetOrCreateProducer();
            var message = _options.MessageBuilder(_options);

            var result = await producer.ProduceAsync(_options.Topic ?? KafkaHealthCheckBuilderExtensions.DEFAULT_TOPIC, message, cancellationToken).ConfigureAwait(false);

            if (result.Status == PersistenceStatus.NotPersisted)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, description: $"Message is not persisted or a failure is raised on health check for kafka.");
            }

            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, exception: ex);
        }
    }

    private IProducer<string, string> GetOrCreateProducer()
    {
        lock (_producerLock)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(KafkaHealthCheck));

            return _producer ??= _options.ProducerFactory?.Invoke() ?? BuildProducer();
        }
    }

    private IProducer<string, string> BuildProducer()
    {
        var builder = new ProducerBuilder<string, string>(_options.Configuration);
        _options.Configure?.Invoke(builder);
        return builder.Build();
    }

    public virtual void Dispose()
    {
        IProducer<string, string>? producer;
        lock (_producerLock)
        {
            _disposed = true;
            producer = _producer;
            _producer = null;
        }

        producer?.Dispose();
    }
}
