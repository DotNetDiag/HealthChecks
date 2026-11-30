using KurrentDB.Client;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthChecks.KurrentDB;

/// <summary>
/// Checks whether a gRPC connection can be made to KurrentDB using the supplied connection string.
/// </summary>
public class KurrentDBHealthCheck : IHealthCheck, IDisposable
{
    private readonly KurrentDBClient _client;

    public KurrentDBHealthCheck(string connectionString)
    {
        ArgumentNullException.ThrowIfNull(connectionString);

        _client = new KurrentDBClient(KurrentDBClientSettings.Create(connectionString));
    }

    /// <inheritdoc/>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var readAllStreamResult = _client.ReadAllAsync(
                direction: Direction.Backwards,
                position: Position.End,
                maxCount: 1,
                cancellationToken: cancellationToken);

            await foreach (var _ in readAllStreamResult.Messages.WithCancellation(cancellationToken))
            {
                // If there are messages in the response,
                // that means we successfully connected to KurrentDB
                return HealthCheckResult.Healthy();
            }

            return new HealthCheckResult(context.Registration.FailureStatus, "Failed to connect to KurrentDB.");
        }
        catch (Exception exception)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, exception: exception);
        }
    }

    public virtual void Dispose() => _client.Dispose();
}
