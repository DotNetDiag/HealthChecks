namespace HealthChecks.Hazelcast;

/// <summary>
/// Options for <see cref="HazelcastHealthCheck"/>.
/// </summary>
public sealed class HazelcastHealthCheckOptions
{
    /// <summary>
    /// When enabled, the check also requests the cluster's distributed object metadata.
    /// </summary>
    public bool CheckDistributedObjects { get; set; }
}
