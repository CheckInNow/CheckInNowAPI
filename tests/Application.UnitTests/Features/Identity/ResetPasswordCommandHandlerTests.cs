using Application.Features.Identity.ResetPassword;
using Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace Application.UnitTests.Features.Identity;

public sealed class ResetPasswordCommandHandlerTests
{
    private const string RawToken = "ab+c/d==";
    private const string NewPassword = "NewPassword1";

    private readonly UserManager<ApplicationUser> _userManager = IdentityTestHelpers.CreateUserManager();
    private readonly ResetPasswordCommandHandler _handler;
    private readonly ApplicationUser _user = new()
    {
        Id = Guid.NewGuid(),
        Email = "jan@example.com",
        EmailConfirmed = true,
        RefreshToken = "refresh-hash",
        RefreshTokenExpiryTime = DateTimeOffset.UtcNow.AddDays(7)
    };

    public ResetPasswordCommandHandlerTests()
    {
        _handler = new ResetPasswordCommandHandler(_userManager);

        _userManager.FindByEmailAsync(_user.Email!).Returns(_user);
        _userManager.VerifyUserTokenAsync(
                Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(true);
        _userManager.ResetPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(IdentityResult.Success);
    }

    private ResetPasswordCommand ValidCommand() =>
        new(_user.Email!, IdentityTestHelpers.Encode(RawToken), NewPassword);

    [Fact]
    public async Task Handle_Should_Decode_Token_And_Reset_Password()
    {
        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _userManager.Received(1).VerifyUserTokenAsync(
            _user,
            _userManager.Options.Tokens.PasswordResetTokenProvider,
            UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
            RawToken);
        await _userManager.Received(1).ResetPasswordAsync(_user, RawToken, NewPassword);
    }

    [Fact]
    public async Task Handle_Should_Revoke_Refresh_Token()
    {
        // Act
        await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        _user.RefreshToken.Should().BeNull();
        _user.RefreshTokenExpiryTime.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_Set_First_Password_For_User_Without_Password()
    {
        // Arrange
        _user.PasswordHash = null;

        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _userManager.Received(1).ResetPasswordAsync(_user, RawToken, NewPassword);
    }

    [Fact]
    public async Task Handle_Should_Confirm_Email_When_Not_Confirmed()
    {
        // Arrange
        _user.EmailConfirmed = false;

        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _user.EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Should_Lift_Temporary_Lockout()
    {
        // Arrange
        _user.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(10);
        _user.AccessFailedCount = 5;

        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _user.LockoutEnd.Should().BeNull();
        _user.AccessFailedCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_Should_Fail_And_Keep_Ban_When_User_Is_Banned()
    {
        // Arrange
        _user.LockoutEnd = DateTimeOffset.MaxValue;

        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Auth.InvalidResetToken");
        _user.LockoutEnd.Should().Be(DateTimeOffset.MaxValue);
        await _userManager.DidNotReceive().ResetPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Fail_When_User_Not_Found()
    {
        // Arrange
        _userManager.FindByEmailAsync(Arg.Any<string>()).ReturnsNull();

        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Auth.InvalidResetToken");
    }

    [Fact]
    public async Task Handle_Should_Fail_When_Token_Is_Not_Valid_Base64Url()
    {
        // Act
        var result = await _handler.Handle(
            new ResetPasswordCommand(_user.Email!, "not*base64", NewPassword),
            TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Auth.InvalidResetToken");
        await _userManager.DidNotReceive().ResetPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Fail_Without_Changes_When_Token_Is_Invalid()
    {
        // Arrange
        _userManager.VerifyUserTokenAsync(
                Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(false);

        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Auth.InvalidResetToken");
        _user.RefreshToken.Should().Be("refresh-hash");
        await _userManager.DidNotReceive().ResetPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Return_Invalid_Token_When_Reset_Reports_Invalid_Token()
    {
        // Arrange
        _userManager.ResetPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(IdentityResult.Failed(new IdentityErrorDescriber().InvalidToken()));

        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Auth.InvalidResetToken");
    }

    [Fact]
    public async Task Handle_Should_Return_Password_Errors_When_Password_Does_Not_Meet_Policy()
    {
        // Arrange
        _userManager.ResetPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(IdentityResult.Failed(new IdentityErrorDescriber().PasswordRequiresDigit()));

        // Act
        var result = await _handler.Handle(ValidCommand(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Auth.InvalidPassword");
        result.Error.Type.Should().Be(Domain.Common.ErrorType.Validation);
    }
}
