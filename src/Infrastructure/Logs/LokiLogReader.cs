using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Application.Abstractions.Logs;
using Domain.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Logs;

public sealed class LokiLogReader(HttpClient httpClient, IConfiguration configuration,
    ILogger<LokiLogReader> logger) : ILogReader
{
    public async Task<Result<IReadOnlyList<LogEntry>>> ReadAsync(LogSearch search, CancellationToken cancellationToken = default)
    {
        var baseUrl = configuration["LOKI_URL"];
        var user = configuration["LOKI_USER"];
        var token = configuration["LOKI_TOKEN"];
        var serviceName = configuration["LOKI_SERVICE_NAME"];

        if (string.IsNullOrWhiteSpace(serviceName))
        {
            serviceName = configuration["OTEL_SERVICE_NAME"];
        }

        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(user)
            || string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(serviceName))
        {
            logger.LogWarning("Loki is not configured.");
            return Result.Failure<IReadOnlyList<LogEntry>>(
                Error.Unavailable("Logs.NotConfigured", "Logs are not configured on this environment."));
        }

        var uri = $"{baseUrl.TrimEnd('/')}/loki/api/v1/query_range"
            + $"?query={Uri.EscapeDataString(BuildQuery(serviceName, search))}"
            + $"&start={ToUnixNanoseconds(search.From)}"
            + $"&end={ToUnixNanoseconds(search.To)}"
            + $"&limit={search.Limit}"
            + "&direction=backward";

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{token}")));

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Loki returned {StatusCode} for a logs query", (int)response.StatusCode);
                return Result.Failure<IReadOnlyList<LogEntry>>(
                    Error.Unavailable("Logs.Unavailable", "Logs are temporarily unavailable."));
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var lokiData = await JsonSerializer.DeserializeAsync<LokiQueryRangeResponse>(stream,
                JsonSerializerOptions.Web, cancellationToken);

            var mappedLokiQueryResponse = MapToLogEntries(lokiData);

            return Result.Success<IReadOnlyList<LogEntry>>(mappedLokiQueryResponse);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Loki request failed");
            return Result.Failure<IReadOnlyList<LogEntry>>(
                    Error.Unavailable("Logs.Unavailable", "Logs are temporarily unavailable."));
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Loki request timed out");
            return Result.Failure<IReadOnlyList<LogEntry>>(
                    Error.Unavailable("Logs.Unavailable", "Logs are temporarily unavailable."));
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException)
        {
            logger.LogError(ex, "Loki returned an unexpected response");
            return Result.Failure<IReadOnlyList<LogEntry>>(
                    Error.Unavailable("Logs.Unavailable", "Logs are temporarily unavailable."));
        }
    }

    private static string BuildQuery(string serviceName, LogSearch search)
    {
        var query = new StringBuilder($"{{service_name=`{serviceName}`}}");

        if (search.Level is not null)
        {
            query.Append($" | detected_level=`{search.Level}`");
        }

        if (search.Search is not null)
        {
            query.Append($" |= `{search.Search}`");
        }

        return query.ToString();
    }

    private static long ToUnixNanoseconds(DateTimeOffset value)
    {
        return (value.UtcTicks - DateTimeOffset.UnixEpoch.UtcTicks) * 100;
    }

    private static List<LogEntry> MapToLogEntries(LokiQueryRangeResponse? lokiData)
    {
        var entriesResponse = new List<LogEntry>();
        var streams = lokiData?.Data?.Result;

        if (streams is null)
        {
            return entriesResponse;
        }

        foreach (var stream in streams)
        {
            if (stream.Values is null)
            {
                continue;
            }

            var streamLabels = stream.Stream ?? new Dictionary<string, string>();

            var level = streamLabels.GetValueOrDefault("detected_level") ?? streamLabels.GetValueOrDefault("level") ?? "unknown";
            var source = streamLabels.GetValueOrDefault("SourceContext");
            var traceId = streamLabels.GetValueOrDefault("trace_id");

            foreach (var value in stream.Values)
            {
                if (value.Length < 2 || value[0] is null)
                {
                    continue;
                }

                var nanoseconds = long.Parse(value[0]!, CultureInfo.InvariantCulture);
                var timestamp = DateTimeOffset.UnixEpoch.AddTicks(nanoseconds / 100);
                var line = value[1] ?? string.Empty;

                entriesResponse.Add(new LogEntry(timestamp, level, line, source, traceId));
            }
        }

        return entriesResponse.OrderByDescending(entry => entry.Timestamp).ToList();
    }
}
