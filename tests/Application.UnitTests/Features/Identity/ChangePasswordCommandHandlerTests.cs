using Application.Abstractions.Identity;
using Application.Features.Identity.ChangePassword;
using Domain.Common;
using Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using NSubstitute;

namespace Application.UnitTests.Features.Identity;

public sealed class ChangePasswordCommandHandlerTests
{
    private const string CurrentPassword = "OldPassword1";
    private const string NewPassword = "NewPassword1";

    private readonly UserManager<ApplicationUser> _userManager = IdentityTestHelpers.CreateUserManager();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ChangePasswordCommandHandler _handler;
    private readonly ApplicationUser _user = new() { Id = Guid.NewGuid(), Email = "jan@example.com" };
    private readonly TokenResponse _tokenResponse = new("access", "refresh", DateTime.UtcNow.AddMinutes(15));

    public ChangePasswordCommandHandlerTests()
    {
        _handler = new ChangePasswordCommandHandler(_currentUser, _tokens, _userManager);

        _currentUser.UserId.Returns(_user.Id);
        _userManager.FindByIdAsync(_user.Id.ToString()).Returns(_user);
        _userManager.IsLockedOutAsync(_user).Returns(false);
        _userManager.HasPasswordAsync(_user).Returns(true);
        _userManager.ChangePasswordAsync(_user, Arg.Any<string>(), Arg.Any<string>()).Returns(IdentityResult.Success);
        _userManager.AddPasswordAsync(_user, Arg.Any<string>()).Returns(IdentityResult.Success);
        _tokens.GenerateTokenAsync(_user, Arg.Any<CancellationToken>()).Returns(_tokenResponse);
    }

    [Fact]
    public async Task Handle_Should_Change_Password_And_Return_New_Tokens()
    {
        // Arrange
        var command = new ChangePasswordCommand(CurrentPassword, NewPassword, NewPassword);

        // Act
        var result = await _handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(_tokenResponse);
        await _userManager.Received(1).ChangePasswordAsync(_user, CurrentPassword, NewPassword);
        await _userManager.DidNotReceive().AddPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
        await _tokens.Received(1).GenerateTokenAsync(_user, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_Account_Has_No_Password()
    {
        // Arrange
        _userManager.HasPasswordAsync(_user).Returns(false);
        var command = new ChangePasswordCommand(null, NewPassword, NewPassword);

        // Act
        var result = await _handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Password.NotSet");
        await _userManager.DidNotReceive().AddPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
        await _userManager.DidNotReceive().ChangePasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
        await _tokens.DidNotReceive().GenerateTokenAsync(Arg.Any<ApplicationUser>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_Should_Return_Validation_When_Current_Password_Is_Missing(string? currentPassword)
    {
        // Arrange
        var command = new ChangePasswordCommand(currentPassword, NewPassword, NewPassword);

        // Act
        var result = await _handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Auth.CurrentPasswordRequired");
        await _userManager.DidNotReceive().ChangePasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
        await _tokens.DidNotReceive().GenerateTokenAsync(Arg.Any<ApplicationUser>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Return_Validation_And_Count_Failed_Attempt_When_Current_Password_Is_Wrong()
    {
        // Arrange
        _userManager.ChangePasswordAsync(_user, Arg.Any<string>(), Arg.Any<string>())
            .Returns(IdentityResult.Failed(new IdentityError { Code = "PasswordMismatch", Description = "Incorrect password." }));
        var command = new ChangePasswordCommand("WrongPassword1", NewPassword, NewPassword);

        // Act
        var result = await _handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Auth.InvalidCurrentPassword");
        await _userManager.Received(1).AccessFailedAsync(_user);
        await _tokens.DidNotReceive().GenerateTokenAsync(Arg.Any<ApplicationUser>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Return_Validation_Without_Counting_Failed_Attempt_When_New_Password_Is_Rejected()
    {
        // Arrange
        _userManager.ChangePasswordAsync(_user, Arg.Any<string>(), Arg.Any<string>())
            .Returns(IdentityResult.Failed(new IdentityError { Code = "PasswordTooShort", Description = "Password is too short." }));
        var command = new ChangePasswordCommand(CurrentPassword, NewPassword, NewPassword);

        // Act
        var result = await _handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Auth.InvalidPassword");
        await _userManager.DidNotReceive().AccessFailedAsync(Arg.Any<ApplicationUser>());
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_User_Is_Locked_Out()
    {
        // Arrange
        _userManager.IsLockedOutAsync(_user).Returns(true);
        var command = new ChangePasswordCommand(CurrentPassword, NewPassword, NewPassword);

        // Act
        var result = await _handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Code.Should().Be("Auth.LockedOut");
        await _userManager.DidNotReceive().ChangePasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>(), Arg.Any<string>());
        await _userManager.DidNotReceive().AddPasswordAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
        await _tokens.DidNotReceive().GenerateTokenAsync(Arg.Any<ApplicationUser>(), Arg.Any<CancellationToken>());
    }
}
