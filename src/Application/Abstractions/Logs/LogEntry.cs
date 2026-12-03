namespace Application.Abstractions.Logs;

public sealed record LogEntry(DateTimeOffset Timestamp, string Level, string Message, string? Source, string? TraceId);
