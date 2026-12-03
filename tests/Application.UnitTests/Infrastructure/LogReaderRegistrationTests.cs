using Application.Abstractions.Logs;
using FluentAssertions;
using Infrastructure;
using Infrastructure.Logs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Application.UnitTests.Infrastructure;

public sealed class LogReaderRegistrationTests
{
    private static ServiceProvider BuildProvider(string? lokiUrl)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LOKI_URL"] = lokiUrl,
                ["Jwt:Secret"] = "unit-test-secret-that-is-long-enough-123"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddInfrastructure(configuration);

        return services.BuildServiceProvider();
    }

    [Theory]
    [InlineData("https://logs-prod-test.grafana.net")]
    [InlineData(null)]
    [InlineData("")]
    public void AddInfrastructure_Should_Always_Register_Loki_Reader(string? lokiUrl)
    {
        // Arrange
        using var serviceProvider = BuildProvider(lokiUrl);
        using var scope = serviceProvider.CreateScope();

        // Act
        var reader = scope.ServiceProvider.GetRequiredService<ILogReader>();

        // Assert
        reader.Should().BeOfType<LokiLogReader>();
    }
}
