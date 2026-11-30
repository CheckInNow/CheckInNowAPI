using System.Security.Cryptography;
using System.Text;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using NSubstitute;

namespace Application.UnitTests.Features.Identity;

public sealed class TokenServiceTests
{
    private readonly UserManager<ApplicationUser> _userManager = IdentityTestHelpers.CreateUserManager();
    private readonly ApplicationUser _user = new()
    {
        Id = Guid.NewGuid(),
        Email = "jan@example.com",
        UserName = "jan@example.com",
        FirstName = "Jan",
        LastName = "Kowalski"
    };
    private readonly TokenService _service;

    public TokenServiceTests()
    {
        var configuration = Substitute.For<IConfiguration>();
        configuration["Jwt:Secret"].Returns("test-secret-key-that-is-at-least-32-characters-long");
        configuration["Jwt:Issuer"].Returns("test-issuer");
        configuration["Jwt:Audience"].Returns("test-audience");
        configuration["Jwt:ExpirationInMinutes"].Returns("15");
        configuration["Jwt:RefreshTokenExpirationInDays"].Returns("7");

        _userManager.GetRolesAsync(_user).Returns(new List<string>() as IList<string>);
        _userManager.FindByIdAsync(_user.Id.ToString()).Returns(_user);
        _userManager.UpdateAsync(Arg.Any<ApplicationUser>()).Returns(IdentityResult.Success);

        _service = new TokenService(_userManager, configuration);
    }

    [Fact]
    public async Task GenerateTokenAsync_Should_Store_Only_Hash_Of_Refresh_Token()
    {
        // Act
        var token = await _service.GenerateTokenAsync(_user, TestContext.Current.CancellationToken);

        // Assert
        _user.RefreshToken.Should().NotBe(token.RefreshToken);
        _user.RefreshToken.Should().Be(Hash(token.RefreshToken));
        _user.RefreshTokenExpiryTime.Should().BeAfter(DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task RefreshTokenAsync_Should_Issue_New_Token_When_Refresh_Token_Matches_Hash()
    {
        // Arrange
        var first = await _service.GenerateTokenAsync(_user, TestContext.Current.CancellationToken);

        // Act
        var second = await _service.RefreshTokenAsync(first.AccessToken, first.RefreshToken, TestContext.Current.CancellationToken);

        // Assert
        second.RefreshToken.Should().NotBe(first.RefreshToken);
        _user.RefreshToken.Should().Be(Hash(second.RefreshToken));
    }

    [Fact]
    public async Task RefreshTokenAsync_Should_Reject_Old_Refresh_Token_After_Rotation()
    {
        // Arrange
        var first = await _service.GenerateTokenAsync(_user, TestContext.Current.CancellationToken);
        await _service.RefreshTokenAsync(first.AccessToken, first.RefreshToken, TestContext.Current.CancellationToken);

        // Act
        var act = () => _service.RefreshTokenAsync(first.AccessToken, first.RefreshToken, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task RefreshTokenAsync_Should_Reject_Stored_Hash_Presented_As_Token()
    {
        // Arrange
        var token = await _service.GenerateTokenAsync(_user, TestContext.Current.CancellationToken);
        var storedHash = _user.RefreshToken!;

        // Act
        var act = () => _service.RefreshTokenAsync(token.AccessToken, storedHash, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task RefreshTokenAsync_Should_Reject_Wrong_Refresh_Token()
    {
        // Arrange
        var token = await _service.GenerateTokenAsync(_user, TestContext.Current.CancellationToken);

        // Act
        var act = () => _service.RefreshTokenAsync(token.AccessToken, "wrong-token", TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task RefreshTokenAsync_Should_Reject_Expired_Refresh_Token()
    {
        // Arrange
        var token = await _service.GenerateTokenAsync(_user, TestContext.Current.CancellationToken);
        _user.RefreshTokenExpiryTime = DateTimeOffset.UtcNow.AddMinutes(-1);

        // Act
        var act = () => _service.RefreshTokenAsync(token.AccessToken, token.RefreshToken, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task RefreshTokenAsync_Should_Reject_Revoked_Refresh_Token()
    {
        // Arrange
        var token = await _service.GenerateTokenAsync(_user, TestContext.Current.CancellationToken);
        _user.RefreshToken = null;
        _user.RefreshTokenExpiryTime = null;

        // Act
        var act = () => _service.RefreshTokenAsync(token.AccessToken, token.RefreshToken, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-jwt")]
    [InlineData("aaa.bbb.ccc")]
    public async Task RefreshTokenAsync_Should_Throw_InvalidOperation_For_Malformed_Access_Token(string accessToken)
    {
        // Act
        var act = () => _service.RefreshTokenAsync(accessToken, "refresh", TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    private static string Hash(string token) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
