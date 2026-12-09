using Application.Features.Identity.ForgotPassword;
using Application.Features.Identity.ResetPassword;
using FluentAssertions;

namespace Application.UnitTests.Features.Identity;

public sealed class PasswordResetValidatorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void ForgotPasswordValidator_Should_Reject_Invalid_Email(string email)
    {
        new ForgotPasswordValidator().Validate(new ForgotPasswordCommand(email)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ForgotPasswordValidator_Should_Accept_Valid_Email()
    {
        new ForgotPasswordValidator().Validate(new ForgotPasswordCommand("jan@example.com")).IsValid.Should().BeTrue();
    }

    [Fact]
    public void ResetPasswordValidator_Should_Accept_Valid_Command()
    {
        new ResetPasswordValidator()
            .Validate(new ResetPasswordCommand(Guid.NewGuid(), "token", "Password1"))
            .IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(false, "token", "Password1")]
    [InlineData(true, "", "Password1")]
    [InlineData(true, "token", "")]
    [InlineData(true, "token", "Pa1")]
    public void ResetPasswordValidator_Should_Reject_Invalid_Command(bool hasUserId, string token, string password)
    {
        new ResetPasswordValidator()
            .Validate(new ResetPasswordCommand(hasUserId ? Guid.NewGuid() : Guid.Empty, token, password))
            .IsValid.Should().BeFalse();
    }
}
