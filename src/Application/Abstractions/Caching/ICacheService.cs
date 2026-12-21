namespace Application.Abstractions.Caching;

public interface ICacheService
{
    Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> loadFromSource,
        IEnumerable<string> tags,
        TimeSpan? expiration,
        CancellationToken cancellationToken);

    Task RemoveByTagAsync(IEnumerable<string> tags, CancellationToken cancellationToken);
}
