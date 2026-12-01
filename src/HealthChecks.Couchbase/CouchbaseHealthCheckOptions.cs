using Couchbase;

namespace HealthChecks.Couchbase;

/// <summary>
/// Options for a Couchbase SDK ping.
/// </summary>
public sealed class CouchbaseHealthCheckOptions
{
    /// <summary>
    /// Optional bucket to open and ping. When omitted, the check pings the cluster.
    /// </summary>
    public string? BucketName { get; set; }

    /// <summary>
    /// Services that must each have a responding endpoint. Defaults to the key/value service.
    /// </summary>
    public ICollection<ServiceType> ServiceTypes { get; } = [ServiceType.KeyValue];
}
