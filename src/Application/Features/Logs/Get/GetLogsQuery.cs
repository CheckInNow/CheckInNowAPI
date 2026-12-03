using Application.Abstractions.Logs;
using Application.Abstractions.Messaging;

namespace Application.Features.Logs.Get;

public sealed record GetLogsQuery(
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    string? Level = null,
    string? Search = null,
    int Limit = 100) : IQuery<IReadOnlyList<LogEntry>>;
