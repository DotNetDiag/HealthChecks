using System.Collections.Concurrent;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace HealthChecks.Redis;

/// <summary>
/// A health check for Redis services.
/// </summary>
public class RedisHealthCheck : IHealthCheck
{
    private static readonly ConcurrentDictionary<string, IConnectionMultiplexer> _connections = new();
    private readonly string? _redisConnectionString;
    private readonly IConnectionMultiplexer? _connectionMultiplexer;
    private readonly Func<IConnectionMultiplexer>? _connectionMultiplexerFactory;
    private readonly Func<CancellationToken, Task<IConnectionMultiplexer>>? _asyncConnectionMultiplexerFactory;

    public RedisHealthCheck(string redisConnectionString)
    {
        _redisConnectionString = Guard.ThrowIfNull(redisConnectionString);
    }

    public RedisHealthCheck(IConnectionMultiplexer connectionMultiplexer)
    {
        _connectionMultiplexer = Guard.ThrowIfNull(connectionMultiplexer);
    }

    /// <summary>
    /// Creates an instance of <seealso cref="RedisHealthCheck"/> that calls provided factory when needed for the first time.
    /// </summary>
    /// <param name="connectionMultiplexerFactory">The factory method that connects to Redis.</param>
    /// <remarks>
    /// A call to <seealso cref="ConnectionMultiplexer.Connect(ConfigurationOptions, TextWriter?)"/> throws
    /// when it is not possible to connect to the redis server(s). The call should not be invoked when
    /// <seealso cref="HealthCheckRegistration"/> is created, but when <seealso cref="RedisHealthCheck"/> needs the
    /// <seealso cref="IConnectionMultiplexer"/> for the first time, so exceptions can be handled gracefully.
    /// </remarks>
    internal RedisHealthCheck(Func<IConnectionMultiplexer> connectionMultiplexerFactory)
    {
        _connectionMultiplexerFactory = Guard.ThrowIfNull(connectionMultiplexerFactory);
    }

    internal RedisHealthCheck(Func<CancellationToken, Task<IConnectionMultiplexer>> connectionMultiplexerFactory)
    {
        _asyncConnectionMultiplexerFactory = Guard.ThrowIfNull(connectionMultiplexerFactory);
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        bool isSentinelManaged = false;

        try
        {
            IConnectionMultiplexer? connection = _connectionMultiplexer ?? _connectionMultiplexerFactory?.Invoke();

            if (connection is null && _asyncConnectionMultiplexerFactory is not null)
            {
                try
                {
                    connection = Guard.ThrowIfNull(
                        await _asyncConnectionMultiplexerFactory(cancellationToken).ConfigureAwait(false));
                }
                catch (OperationCanceledException)
                {
                    return new HealthCheckResult(context.Registration.FailureStatus, description: "Healthcheck timed out");
                }
            }

            if (_redisConnectionString is not null && !_connections.TryGetValue(_redisConnectionString, out connection))
            {
                try
                {
                    var connectionMultiplexerTask = ConnectionMultiplexer.ConnectAsync(_redisConnectionString!);
                    connection = await TimeoutAsync(connectionMultiplexerTask, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return new HealthCheckResult(context.Registration.FailureStatus, description: "Healthcheck timed out");
                }

                if (!_connections.TryAdd(_redisConnectionString, connection))
                {
                    // Dispose new connection which we just created, because we don't need it.
                    connection.Dispose();
                    connection = _connections[_redisConnectionString];
                }
            }

            isSentinelManaged = _redisConnectionString is { } redisConnectionString
                ? !string.IsNullOrEmpty(ConfigurationOptions.Parse(redisConnectionString).ServiceName)
                : connection is ConnectionMultiplexer redisConnection && HasSerializedSentinelServiceName(redisConnection);

            if (isSentinelManaged)
            {
                // StackExchange.Redis tracks Sentinel promotions on the managed connection.
                // A replica or a formerly configured primary is not required to respond.
                cancellationToken.ThrowIfCancellationRequested();
                var pingTask = connection!.GetDatabase().PingAsync(CommandFlags.DemandMaster);
                await TimeoutAsync(pingTask, cancellationToken).ConfigureAwait(false);
                return HealthCheckResult.Healthy();
            }

            foreach (var endPoint in connection!.GetEndPoints(configuredOnly: true))
            {
                var server = connection.GetServer(endPoint);

                if (server.ServerType != ServerType.Cluster)
                {
                    await connection.GetDatabase().PingAsync().ConfigureAwait(false);
                    await server.PingAsync().ConfigureAwait(false);
                }
                else
                {
                    var clusterInfo = await server.ExecuteAsync("CLUSTER", "INFO").ConfigureAwait(false);

                    if (clusterInfo is object && !clusterInfo.IsNull)
                    {
                        if (!clusterInfo.ToString()!.Contains("cluster_state:ok"))
                        {
                            //cluster info is not ok!
                            return new HealthCheckResult(context.Registration.FailureStatus, description: $"INFO CLUSTER is not on OK state for endpoint {endPoint}");
                        }
                    }
                    else
                    {
                        //cluster info cannot be read for this cluster node
                        return new HealthCheckResult(context.Registration.FailureStatus, description: $"INFO CLUSTER is null or can't be read for endpoint {endPoint}");
                    }
                }
            }

            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            // Keep Sentinel subscriptions active across transient probe failures and promotions.
            if (_redisConnectionString is not null && !isSentinelManaged)
            {
                _connections.TryRemove(_redisConnectionString, out var connection);
#pragma warning disable IDISP007 // Don't dispose injected [false positive here]
                connection?.Dispose();
#pragma warning restore IDISP007 // Don't dispose injected
            }
            return new HealthCheckResult(context.Registration.FailureStatus, exception: ex);
        }
    }

    private static bool HasSerializedSentinelServiceName(ConnectionMultiplexer connection)
    {
        // The SDK serializes endpoints, then the optional client name and service name, then all other options.
        // Later option values can contain unescaped commas, so stop as soon as we reach any other option.
        var configuration = connection.Configuration.AsSpan();
        int firstEquals = configuration.IndexOf('=');
        if (firstEquals < 0)
            return false;

        var prefix = configuration.Slice(0, firstEquals);
        int firstOption = prefix.LastIndexOf(',') + 1;
        var endpoints = prefix.Slice(0, firstOption);
        if (endpoints.StartsWith("!".AsSpan(), StringComparison.Ordinal)
            || endpoints.IndexOf(",!".AsSpan(), StringComparison.Ordinal) >= 0)
            return false; // Unix socket paths can themselves contain option delimiters.

        var options = configuration.Slice(firstOption);
        const string clientNameOption = "name=";
        if (options.StartsWith(clientNameOption.AsSpan(), StringComparison.Ordinal))
        {
            var nameAndOptions = options.Slice(clientNameOption.Length);
            string clientName = connection.ClientName;
            if (!nameAndOptions.StartsWith(clientName.AsSpan(), StringComparison.Ordinal)
                || nameAndOptions.Length <= clientName.Length
                || nameAndOptions[clientName.Length] != ',')
                return false;

            options = nameAndOptions.Slice(clientName.Length + 1);
        }

        const string serviceNameOption = "serviceName=";
        return options.StartsWith(serviceNameOption.AsSpan(), StringComparison.Ordinal)
            && options.Length > serviceNameOption.Length
            && options[serviceNameOption.Length] != ',';
    }

    // Remove when https://github.com/StackExchange/StackExchange.Redis/issues/1039 is done
    private static async Task<T> TimeoutAsync<T>(Task<T> task, CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var completedTask = await Task.
            WhenAny(task, Task.Delay(Timeout.Infinite, timeoutCts.Token))
            .ConfigureAwait(false);

        if (completedTask == task)
        {
            timeoutCts.Cancel();
            return await task.ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
        throw new OperationCanceledException();
    }
}
