using Application.Abstractions.Logs;
using Domain.Common;

namespace IntegrationTests.Fakes;

internal sealed class FakeLogReader : ILogReader
{
    public Task<Result<IReadOnlyList<LogEntry>>> ReadAsync(LogSearch search, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success<IReadOnlyList<LogEntry>>([]));
}
