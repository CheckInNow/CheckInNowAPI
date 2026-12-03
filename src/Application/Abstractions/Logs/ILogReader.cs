using Domain.Common;

namespace Application.Abstractions.Logs;

public interface ILogReader
{
    Task<Result<IReadOnlyList<LogEntry>>> ReadAsync(LogSearch search, CancellationToken cancellationToken = default);
}
