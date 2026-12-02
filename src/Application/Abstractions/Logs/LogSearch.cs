namespace Application.Abstractions.Logs;

public sealed record LogSearch(DateTimeOffset From, DateTimeOffset To, string? Level, string? Search, int Limit);
