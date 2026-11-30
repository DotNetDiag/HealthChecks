using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using IOFile = System.IO.File;

namespace HealthChecks.Publisher.File;

internal sealed class FileHealthCheckPublisher : IHealthCheckPublisher
{
    private readonly string _filePath;
    private readonly HashSet<string> _healthCheckNames;
    private readonly object _fileLock = new();

    public FileHealthCheckPublisher(FileHealthCheckPublisherOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.FilePath))
        {
            throw new ArgumentException("A health check file path is required.", nameof(options));
        }

        if (options.HealthCheckNames.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Health check names must not be blank.", nameof(options));
        }

        _filePath = Path.GetFullPath(options.FilePath);
        if (string.IsNullOrEmpty(Path.GetFileName(_filePath)))
        {
            throw new ArgumentException("The health check file path must include a file name.", nameof(options));
        }

        _healthCheckNames = new HashSet<string>(options.HealthCheckNames, StringComparer.OrdinalIgnoreCase);
    }

    public Task PublishAsync(HealthReport report, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entries = report.Entries
            .Where(entry => _healthCheckNames.Count == 0 || _healthCheckNames.Contains(entry.Key))
            .ToArray();

        if (entries.Length == 0 || entries.Length < _healthCheckNames.Count)
        {
            return Task.CompletedTask;
        }

        var isHealthy = _healthCheckNames.Count == 0
            ? report.Status == HealthStatus.Healthy
            : entries.All(entry => entry.Value.Status == HealthStatus.Healthy);

        lock (_fileLock)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (isHealthy)
            {
                WriteHealthFile(entries, cancellationToken);
            }
            else
            {
                IOFile.Delete(_filePath);
            }
        }

        return Task.CompletedTask;
    }

    private void WriteHealthFile(KeyValuePair<string, HealthReportEntry>[] entries, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath)!.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var temporaryPath = $"{directory}{Path.DirectorySeparatorChar}.{Guid.NewGuid():N}.tmp";
        var temporaryFileCreated = false;
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporaryFileCreated = true;
                using var writer = new Utf8JsonWriter(stream);
                writer.WriteStartObject();
                writer.WriteString("status", nameof(HealthStatus.Healthy));
                writer.WriteStartObject("checks");
                foreach (var entry in entries)
                {
                    writer.WriteString(entry.Key, entry.Value.Status.ToString());
                }

                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (IOFile.Exists(_filePath))
            {
                IOFile.Replace(temporaryPath, _filePath, destinationBackupFileName: null);
            }
            else
            {
                IOFile.Move(temporaryPath, _filePath);
            }

            temporaryFileCreated = false;
        }
        finally
        {
            if (temporaryFileCreated)
            {
                IOFile.Delete(temporaryPath);
            }
        }
    }
}
