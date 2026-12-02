using Application.Abstractions.Logs;
using Application.Abstractions.Messaging;
using Domain.Common;

namespace Application.Features.Logs.Get;

public sealed class GetLogsQueryHandler(ILogReader logReader)
    : IQueryHandler<GetLogsQuery, IReadOnlyList<LogEntry>>
{
    public async Task<Result<IReadOnlyList<LogEntry>>> Handle(GetLogsQuery query, CancellationToken cancellationToken = default)
    {
        var to = query.To ?? DateTimeOffset.UtcNow;
        var from = query.From ?? to.AddHours(-1);
        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        return await logReader.ReadAsync(
            new LogSearch(from, to, query.Level?.ToLowerInvariant(), search, query.Limit),
            cancellationToken);
    }
}
