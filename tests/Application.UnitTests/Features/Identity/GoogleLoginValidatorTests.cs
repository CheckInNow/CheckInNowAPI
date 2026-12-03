using Application.Features.Identity.Login.GoogleLogin;
using FluentAssertions;

namespace Application.UnitTests.Features.Identity;

public sealed class GoogleLoginValidatorTests
{
    private readonly GoogleLoginValidator _validator = new();

    [Fact]
    public void Validate_Should_Pass_For_Non_Empty_Token()
    {
        _validator.Validate(new GoogleLoginCommand("google-id-token")).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_Should_Fail_When_Token_Is_Empty(string? idToken)
    {
        _validator.Validate(new GoogleLoginCommand(idToken!)).IsValid.Should().BeFalse();
    }
}
