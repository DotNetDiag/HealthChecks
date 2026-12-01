using Hazelcast;
using Hazelcast.Exceptions;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthChecks.Hazelcast;

/// <summary>
/// Checks the application's connection to a Hazelcast cluster.
/// </summary>
public sealed class HazelcastHealthCheck : IHealthCheck
{
    private readonly IHazelcastClient _client;
    private readonly bool _checkDistributedObjects;

    /// <summary>
    /// Creates a health check that uses the application's Hazelcast client.
    /// </summary>
    public HazelcastHealthCheck(IHazelcastClient client, HazelcastHealthCheckOptions? options = default)
    {
        _client = Guard.ThrowIfNull(client);
        _checkDistributedObjects = options?.CheckDistributedObjects ?? false;
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_client.IsActive || !_client.IsConnected)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, description: "The Hazelcast client is not active and connected.");
            }

            if (_checkDistributedObjects)
            {
                await _client.GetDistributedObjectsAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            return HealthCheckResult.Healthy();
        }
        catch (HazelcastException ex)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, exception: ex);
        }
        catch (TimeoutException ex)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, exception: ex);
        }
    }
}
