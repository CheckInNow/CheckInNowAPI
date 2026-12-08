using Application.Features.DoorStaff.Add;
using FluentAssertions;

namespace Application.UnitTests.Features.DoorStaff;

public sealed class AddConferenceDoorStaffValidatorTests
{
    private readonly AddConferenceDoorStaffValidator _validator = new();

    private static AddConferenceDoorStaffCommand ValidCommand() => new(Guid.NewGuid(), "staff@example.com");

    [Fact]
    public void Validate_Should_Pass_For_Valid_Command()
    {
        _validator.Validate(ValidCommand()).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public void Validate_Should_Fail_When_Email_Is_Invalid(string email)
    {
        _validator.Validate(ValidCommand() with { Email = email }).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Fail_When_ConferenceId_Is_Empty()
    {
        _validator.Validate(ValidCommand() with { ConferenceId = Guid.Empty }).IsValid.Should().BeFalse();
    }
}
