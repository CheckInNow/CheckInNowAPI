using Application.Abstractions.Identity;
using Application.Features.Identity.Logout;
using Domain.Common;
using Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace Application.UnitTests.Features.Identity;

public sealed class LogoutCommandHandlerTests
{
    private readonly UserManager<ApplicationUser> _userManager = IdentityTestHelpers.CreateUserManager();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ApplicationUser _user = new()
    {
        Id = Guid.NewGuid(),
        Email = "jan@example.com",
        RefreshToken = "refresh-token-hash",
        RefreshTokenExpiryTime = DateTimeOffset.UtcNow.AddDays(7)
    };
    private readonly LogoutCommandHandler _handler;

    public LogoutCommandHandlerTests()
    {
        _currentUser.UserId.Returns(_user.Id);
        _userManager.FindByIdAsync(_user.Id.ToString()).Returns(_user);
        _userManager.UpdateAsync(Arg.Any<ApplicationUser>()).Returns(IdentityResult.Success);

        _handler = new LogoutCommandHandler(_userManager, _currentUser);
    }

    [Fact]
    public async Task Handle_Should_Revoke_Refresh_Token()
    {
        // Act
        var result = await _handler.Handle(new LogoutCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _user.RefreshToken.Should().BeNull();
        _user.RefreshTokenExpiryTime.Should().BeNull();
        await _userManager.Received(1).UpdateAsync(_user);
    }

    [Fact]
    public async Task Handle_Should_Succeed_Without_Update_When_Token_Is_Already_Revoked()
    {
        // Arrange
        _user.RefreshToken = null;
        _user.RefreshTokenExpiryTime = null;

        // Act
        var result = await _handler.Handle(new LogoutCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _userManager.DidNotReceive().UpdateAsync(Arg.Any<ApplicationUser>());
    }

    [Fact]
    public async Task Handle_Should_Succeed_When_User_No_Longer_Exists()
    {
        // Arrange
        _userManager.FindByIdAsync(_user.Id.ToString()).ReturnsNull();

        // Act
        var result = await _handler.Handle(new LogoutCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _userManager.DidNotReceive().UpdateAsync(Arg.Any<ApplicationUser>());
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Unknown()
    {
        // Arrange
        _currentUser.UserId.Returns((Guid?)null);

        // Act
        var result = await _handler.Handle(new LogoutCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        await _userManager.DidNotReceive().UpdateAsync(Arg.Any<ApplicationUser>());
    }

    [Fact]
    public async Task Handle_Should_Fail_When_Update_Fails()
    {
        // Arrange
        _userManager.UpdateAsync(Arg.Any<ApplicationUser>())
            .Returns(IdentityResult.Failed(new IdentityError { Description = "Concurrency failure." }));

        // Act
        var result = await _handler.Handle(new LogoutCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.UpdateFailed");
    }
}
