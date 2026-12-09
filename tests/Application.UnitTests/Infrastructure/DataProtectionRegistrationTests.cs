using FluentAssertions;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Application.UnitTests.Infrastructure;

public sealed class DataProtectionRegistrationTests
{
    private static ServiceProvider BuildProvider(string? keyVaultKeyId)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DataProtection:KeyVaultKeyId"] = keyVaultKeyId,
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
    [InlineData(null)]
    [InlineData("")]
    public void AddInfrastructure_Should_Store_Keys_In_Database_Without_Encryption_When_Key_Vault_Is_Not_Configured(string? keyVaultKeyId)
    {
        // Arrange
        using var serviceProvider = BuildProvider(keyVaultKeyId);

        // Act
        var options = serviceProvider.GetRequiredService<IOptions<KeyManagementOptions>>().Value;

        // Assert
        options.XmlRepository.Should().BeOfType<EntityFrameworkCoreXmlRepository<AppDbContext>>();
        options.XmlEncryptor.Should().BeNull();
    }

    [Fact]
    public void AddInfrastructure_Should_Encrypt_Keys_When_Key_Vault_Is_Configured()
    {
        // Arrange
        using var serviceProvider = BuildProvider("https://checkinnow-test.vault.azure.net/keys/dataprotection");

        // Act
        var options = serviceProvider.GetRequiredService<IOptions<KeyManagementOptions>>().Value;

        // Assert
        options.XmlRepository.Should().BeOfType<EntityFrameworkCoreXmlRepository<AppDbContext>>();
        options.XmlEncryptor.Should().NotBeNull();
    }
}
