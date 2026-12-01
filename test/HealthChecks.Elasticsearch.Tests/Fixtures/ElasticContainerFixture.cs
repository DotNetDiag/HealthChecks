using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
#if !NET11_0_OR_GREATER
using System.Net.Http.Json;
#endif
using System.Text;
using System.Text.Json;

namespace HealthChecks.Elasticsearch.Tests.Fixtures;

public class ElasticContainerFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ComposeCommandTimeout = TimeSpan.FromSeconds(30);
    private static readonly Uri ElasticsearchServerUri = new("https://localhost:9200");

    public const string ELASTIC_PASSWORD = "abcDEF123!";
    private readonly string _composeFilePath = ResolveComposeFilePath();
    private readonly string _projectName = $"healthchecks-elasticsearch-{Guid.NewGuid():N}";

    public string? ApiKey { get; private set; }

    public string GetConnectionString() => ElasticsearchServerUri.ToString();

    public async ValueTask InitializeAsync()
    {
        try
        {
            await RunComposeAsync(TimeSpan.FromSeconds(150), "up", "--wait", "--wait-timeout", "120").ConfigureAwait(false);

            using var httpClient = CreateHttpClient();
            ApiKey = await SetApiKeyInElasticSearchAsync(httpClient).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            string status = await CollectDiagnosticsAsync("ps", "--all").ConfigureAwait(false);
            string logs = await CollectDiagnosticsAsync("logs", "--no-color", "--tail", "100", "setup", "es01").ConfigureAwait(false);
            throw new InvalidOperationException(
                $"Elasticsearch test fixture initialization failed.{Environment.NewLine}{status}{Environment.NewLine}{logs}",
                exception);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await RunComposeAsync(ComposeCommandTimeout, "down", "--volumes").ConfigureAwait(false);
    }

    private async Task<string> CollectDiagnosticsAsync(params string[] arguments)
    {
        try
        {
            return await RunComposeAsync(ComposeCommandTimeout, arguments).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            return exception.Message;
        }
    }

    private async Task<string> RunComposeAsync(TimeSpan timeout, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("docker")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string argument in new[] { "compose", "--file", _composeFilePath, "--project-name", _projectName })
        {
            startInfo.ArgumentList.Add(argument);
        }

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        string command = $"docker compose {string.Join(' ', arguments)}";
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException($"Could not start {command}.");
        using var cancellation = new CancellationTokenSource(timeout);
        Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
        Task<string> standardError = process.StandardError.ReadToEndAsync();

        try
        {
            await process.WaitForExitAsync(cancellation.Token).ConfigureAwait(false);
            await Task.WhenAll(standardOutput, standardError).WaitAsync(cancellation.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw new TimeoutException($"{command} timed out after {timeout}.", exception);
        }

        string output = (await standardOutput.ConfigureAwait(false)) + (await standardError.ConfigureAwait(false));
        return process.ExitCode == 0
            ? output
            : throw new InvalidOperationException($"{command} exited with code {process.ExitCode}.{Environment.NewLine}{output}");
    }

    private static string ResolveComposeFilePath()
    {
        string[] candidatePaths =
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "docker-compose.yml"),
            Path.Combine(Directory.GetCurrentDirectory(), "Resources", "docker-compose.yml"),
            Path.Combine(Directory.GetCurrentDirectory(), "test", "HealthChecks.Elasticsearch.Tests", "Resources", "docker-compose.yml")
        ];

        return candidatePaths.FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("Could not locate the Elasticsearch docker-compose.yml test resource.");
    }

    private static HttpClient CreateHttpClient()
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = delegate
            {
                return true;
            }
        };

        return new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    private async Task<string> SetApiKeyInElasticSearchAsync(HttpClient httpClient)
    {
        var elasticsearchApiKeyUri = new Uri(ElasticsearchServerUri, "/_security/api_key?pretty");

        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(
            Encoding.ASCII.GetBytes($"elastic:{ELASTIC_PASSWORD}")));

        var deadline = DateTime.UtcNow.Add(StartTimeout);
        HttpStatusCode? lastStatusCode = null;
        string? lastResponseBody = null;
        Exception? lastException = null;

        while (DateTime.UtcNow < deadline)
        {
            try
            {
                using var response = await httpClient.PostAsJsonAsync(elasticsearchApiKeyUri,
                    new { name = "new-api-key", role_descriptors = new { } }).ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    var apiKeyResponse = await response.Content.ReadFromJsonAsync<ApiKeyResponse>().ConfigureAwait(false)
                        ?? throw new JsonException();

                    return apiKeyResponse.Encoded;
                }

                lastStatusCode = response.StatusCode;
                lastResponseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                lastException = null;
            }
            catch (HttpRequestException exception)
            {
                lastException = exception;
            }
            catch (TaskCanceledException exception)
            {
                lastException = exception;
            }

            await Task.Delay(RetryInterval).ConfigureAwait(false);
        }

        throw new InvalidOperationException(
            $"Timed out waiting for Elasticsearch API key creation after {StartTimeout}. Last status code: {lastStatusCode}, last response: {lastResponseBody}",
            lastException);
    }

    private record ApiKeyResponse(string Encoded);
}
