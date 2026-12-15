using Application.Features.SessionRatings.Rate;
using FluentAssertions;

namespace Application.UnitTests.Features.SessionRatings;

public sealed class RateSessionValidatorTests
{
    private readonly RateSessionValidator _validator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Validate_Should_Pass_For_Value_In_Range(int value)
    {
        _validator.Validate(new RateSessionCommand(Guid.NewGuid(), Guid.NewGuid(), value)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Validate_Should_Fail_For_Value_Out_Of_Range(int value)
    {
        _validator.Validate(new RateSessionCommand(Guid.NewGuid(), Guid.NewGuid(), value)).IsValid.Should().BeFalse();
    }
}
