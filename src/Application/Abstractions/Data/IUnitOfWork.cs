namespace Application.Abstractions.Data;

public interface IUnitOfWork
{
    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken);

    Task LockConferenceAsync(Guid conferenceId, CancellationToken cancellationToken);
}
