using FluentAssertions;
using Infrastructure.Caching;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace Application.UnitTests.Infrastructure.Caching;

public sealed class HybridCacheServiceTests
{
    private readonly HybridCacheService _cache;
    private int _factoryCalls;

    public HybridCacheServiceTests()
    {
        var provider = new ServiceCollection().AddHybridCache().Services.BuildServiceProvider();
        _cache = new HybridCacheService(provider.GetRequiredService<HybridCache>());
    }

    private Task<string> GetAsync(string tag) =>
        _cache.GetOrCreateAsync(
            "key",
            _ =>
            {
                _factoryCalls++;
                return Task.FromResult($"value {_factoryCalls}");
            },
            [tag],
            expiration: null,
            TestContext.Current.CancellationToken);

    [Fact]
    public async Task GetOrCreateAsync_Should_Call_Factory_Only_Once_For_Repeated_Reads()
    {
        // Act
        var first = await GetAsync("conference:1");
        var second = await GetAsync("conference:1");

        // Assert
        first.Should().Be("value 1");
        second.Should().Be("value 1");
        _factoryCalls.Should().Be(1);
    }

    [Fact]
    public async Task RemoveByTagAsync_Should_Force_Factory_Call_On_Next_Read()
    {
        // Arrange
        await GetAsync("conference:1");

        // Act
        await _cache.RemoveByTagAsync(["conference:1"], TestContext.Current.CancellationToken);
        var value = await GetAsync("conference:1");

        // Assert
        value.Should().Be("value 2");
        _factoryCalls.Should().Be(2);
    }

    [Fact]
    public async Task RemoveByTagAsync_Should_Not_Affect_Entries_With_Other_Tags()
    {
        // Arrange
        await GetAsync("conference:1");

        // Act
        await _cache.RemoveByTagAsync(["conference:2"], TestContext.Current.CancellationToken);
        var value = await GetAsync("conference:1");

        // Assert
        value.Should().Be("value 1");
        _factoryCalls.Should().Be(1);
    }
}
