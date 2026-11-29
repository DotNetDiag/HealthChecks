namespace HealthChecks.Publisher.File;

/// <summary>Configures a health check publisher that writes a local file.</summary>
public sealed class FileHealthCheckPublisherOptions
{
    /// <summary>Gets or sets the output path. Defaults to <c>healthcheck</c> in the system temporary directory.</summary>
    public string FilePath { get; set; } = Path.Combine(Path.GetTempPath(), "healthcheck");

    /// <summary>
    /// Gets the names of the checks represented by this file. A report must contain every named check
    /// before it can update the file. An empty collection uses all entries in each nonempty report.
    /// </summary>
    public ICollection<string> HealthCheckNames { get; } = new List<string>();
}
