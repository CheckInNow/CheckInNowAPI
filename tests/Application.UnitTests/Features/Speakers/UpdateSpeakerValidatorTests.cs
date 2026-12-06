using Application.Features.Speakers.Update;
using FluentAssertions;

namespace Application.UnitTests.Features.Speakers;

public sealed class UpdateSpeakerValidatorTests
{
    private readonly UpdateSpeakerValidator _validator = new();

    private static UpdateSpeakerCommand ValidCommand() => new(Guid.NewGuid(), Guid.NewGuid(), "Jan", "Kowalski", "Bio");

    [Fact]
    public void Validate_Should_Pass_For_Valid_Command()
    {
        _validator.Validate(ValidCommand()).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_Should_Pass_When_No_Fields_Are_Provided()
    {
        _validator.Validate(ValidCommand() with { FirstName = null, LastName = null, Bio = null }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_Should_Pass_When_Bio_Is_Empty()
    {
        _validator.Validate(ValidCommand() with { Bio = "" }).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_Should_Fail_When_FirstName_Is_Empty(string firstName)
    {
        _validator.Validate(ValidCommand() with { FirstName = firstName }).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_Should_Fail_When_LastName_Is_Empty(string lastName)
    {
        _validator.Validate(ValidCommand() with { LastName = lastName }).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Fail_When_FirstName_Is_Longer_Than_100_Characters()
    {
        _validator.Validate(ValidCommand() with { FirstName = new string('a', 101) }).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Fail_When_LastName_Is_Longer_Than_100_Characters()
    {
        _validator.Validate(ValidCommand() with { LastName = new string('a', 101) }).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Fail_When_Bio_Is_Longer_Than_1000_Characters()
    {
        _validator.Validate(ValidCommand() with { Bio = new string('a', 1001) }).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Fail_When_SpeakerId_Is_Empty()
    {
        _validator.Validate(ValidCommand() with { SpeakerId = Guid.Empty }).IsValid.Should().BeFalse();
    }
}
