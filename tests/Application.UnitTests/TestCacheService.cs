using Application.Abstractions.Caching;

namespace Application.UnitTests;

internal sealed class TestCacheService : ICacheService
{
    public List<string> RemovedTags { get; } = [];

    public Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> loadFromSource,
        IEnumerable<string> tags,
        TimeSpan? expiration,
        CancellationToken cancellationToken) =>
        loadFromSource(cancellationToken);

    public Task RemoveByTagAsync(IEnumerable<string> tags, CancellationToken cancellationToken)
    {
        RemovedTags.AddRange(tags);
        return Task.CompletedTask;
    }
}
