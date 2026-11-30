namespace HealthChecks.Publisher.HealthchecksIO;

/// <summary>Configures one Healthchecks.io publisher destination.</summary>
public sealed class HealthchecksIoPublisherOptions
{
    /// <summary>Gets or sets a non-secret name for identifying the destination in logs.</summary>
    public string Name { get; set; } = "Healthchecks.io";

    /// <summary>Gets the required health check names. An empty collection uses the aggregate report.</summary>
    public ICollection<string> HealthCheckNames { get; } = new List<string>();

    /// <summary>Gets or sets whether a degraded result sends a failure signal. The default is true.</summary>
    public bool TreatDegradedAsFailure { get; set; } = true;
}
