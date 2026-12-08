using Application.Abstractions.Email;
using Application.Abstractions.Shared;
using Application.Features.Identity.ForgotPassword;
using Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NSubstitute.ReturnsExtensions;

namespace Application.UnitTests.Features.Identity;

public sealed class ForgotPasswordCommandHandlerTests
{
    private const string RawToken = "ab+c/d==";

    private readonly UserManager<ApplicationUser> _userManager = IdentityTestHelpers.CreateUserManager();
    private readonly IFrontendLinkBuilder _linkBuilder = Substitute.For<IFrontendLinkBuilder>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly ForgotPasswordCommandHandler _handler;
    private readonly ApplicationUser _user = new()
    {
        Id = Guid.NewGuid(),
        FirstName = "Jan",
        Email = "jan@example.com",
        EmailConfirmed = true,
        PasswordHash = "hash"
    };

    public ForgotPasswordCommandHandlerTests()
    {
        _handler = new ForgotPasswordCommandHandler(
            _userManager, _linkBuilder, _emailSender, NullLogger<ForgotPasswordCommandHandler>.Instance);

        _userManager.FindByEmailAsync(_user.Email!).Returns(_user);
        _userManager.GeneratePasswordResetTokenAsync(_user).Returns(RawToken);
        _linkBuilder.BuildFrontendLinkForEmail(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns("http://frontend/reset-password?email=jan&token=t");
    }

    [Fact]
    public async Task Handle_Should_Send_Reset_Email_With_Encoded_Token_Link()
    {
        // Act
        var result = await _handler.Handle(new ForgotPasswordCommand(_user.Email!), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _linkBuilder.Received(1).BuildFrontendLinkForEmail(
            ForgotPasswordCommandHandler.ResetPasswordAction, _user.Email!, IdentityTestHelpers.Encode(RawToken));
        await _emailSender.Received(1).SendEmailAsync(
            _user.Email!,
            Arg.Any<string>(),
            Arg.Is<string>(text => text.Contains("http://frontend/reset-password?email=jan&token=t")),
            Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Succeed_Without_Sending_When_User_Does_Not_Exist()
    {
        // Arrange
        _userManager.FindByEmailAsync(Arg.Any<string>()).ReturnsNull();

        // Act
        var result = await _handler.Handle(new ForgotPasswordCommand("nobody@example.com"), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _userManager.DidNotReceive().GeneratePasswordResetTokenAsync(Arg.Any<ApplicationUser>());
        await _emailSender.DidNotReceive().SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Succeed_Without_Sending_When_User_Is_Banned()
    {
        // Arrange
        _user.LockoutEnd = DateTimeOffset.MaxValue;

        // Act
        var result = await _handler.Handle(new ForgotPasswordCommand(_user.Email!), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _userManager.DidNotReceive().GeneratePasswordResetTokenAsync(Arg.Any<ApplicationUser>());
        await _emailSender.DidNotReceive().SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Send_Email_When_User_Is_Temporarily_Locked_Out()
    {
        // Arrange
        _user.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(10);

        // Act
        var result = await _handler.Handle(new ForgotPasswordCommand(_user.Email!), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _emailSender.Received(1).SendEmailAsync(_user.Email!, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Send_Email_When_User_Has_No_Password()
    {
        // Arrange
        _user.PasswordHash = null;

        // Act
        var result = await _handler.Handle(new ForgotPasswordCommand(_user.Email!), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _emailSender.Received(1).SendEmailAsync(_user.Email!, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Send_Email_When_Email_Is_Not_Confirmed()
    {
        // Arrange
        _user.EmailConfirmed = false;

        // Act
        var result = await _handler.Handle(new ForgotPasswordCommand(_user.Email!), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        await _emailSender.Received(1).SendEmailAsync(_user.Email!, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Succeed_When_Sending_Email_Fails()
    {
        // Arrange
        _emailSender.SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .ThrowsAsync(new InvalidOperationException("SMTP down"));

        // Act
        var result = await _handler.Handle(new ForgotPasswordCommand(_user.Email!), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }
}
