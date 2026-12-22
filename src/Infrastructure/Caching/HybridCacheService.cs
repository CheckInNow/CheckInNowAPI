using Application.Abstractions.Caching;
using Microsoft.Extensions.Caching.Hybrid;

namespace Infrastructure.Caching;

public sealed class HybridCacheService(HybridCache cache) : ICacheService
{
    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> loadFromSource,
        IEnumerable<string> tags,
        TimeSpan? expiration,
        CancellationToken cancellationToken)
    {
        var options = expiration is null
            ? null
            : new HybridCacheEntryOptions { Expiration = expiration, LocalCacheExpiration = expiration };

        return await cache.GetOrCreateAsync(
            key,
            async ct => await loadFromSource(ct),
            options,
            tags,
            cancellationToken);
    }

    public async Task RemoveByTagAsync(IEnumerable<string> tags, CancellationToken cancellationToken)
    {
        await cache.RemoveByTagAsync(tags, cancellationToken);
    }
}
