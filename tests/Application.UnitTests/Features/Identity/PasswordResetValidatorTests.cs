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
            .Validate(new ResetPasswordCommand("jan@example.com", "token", "Password1"))
            .IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "token", "Password1")]
    [InlineData("not-an-email", "token", "Password1")]
    [InlineData("jan@example.com", "", "Password1")]
    [InlineData("jan@example.com", "token", "")]
    [InlineData("jan@example.com", "token", "Pa1")]
    public void ResetPasswordValidator_Should_Reject_Invalid_Command(string email, string token, string password)
    {
        new ResetPasswordValidator()
            .Validate(new ResetPasswordCommand(email, token, password))
            .IsValid.Should().BeFalse();
    }
}
