using Application.Abstractions.Data;

namespace Application.UnitTests;

internal sealed class InlineUnitOfWork : IUnitOfWork
{
    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken) =>
        operation();

    public Task LockConferenceAsync(Guid conferenceId, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
