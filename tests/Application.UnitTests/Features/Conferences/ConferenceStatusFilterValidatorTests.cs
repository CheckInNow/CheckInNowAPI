using Application.Features.Conferences;
using Application.Features.Conferences.GetAll;
using Application.Features.Conferences.GetMy;
using FluentAssertions;

namespace Application.UnitTests.Features.Conferences;

public sealed class ConferenceStatusFilterValidatorTests
{
    private readonly GetAllConferencesValidator _getAllValidator = new();
    private readonly GetMyConferencesValidator _getMyValidator = new();

    [Theory]
    [InlineData(null)]
    [InlineData(ConferenceStatusFilter.Upcoming)]
    [InlineData(ConferenceStatusFilter.Past)]
    public void Validate_Should_Pass_For_Missing_Or_Defined_Status(ConferenceStatusFilter? status)
    {
        _getAllValidator.Validate(new GetAllConferencesQuery(Status: status)).IsValid.Should().BeTrue();
        _getMyValidator.Validate(new GetMyConferencesQuery(Status: status)).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public void Validate_Should_Fail_For_Undefined_Status(int status)
    {
        var undefined = (ConferenceStatusFilter)status;

        _getAllValidator.Validate(new GetAllConferencesQuery(Status: undefined)).IsValid.Should().BeFalse();
        _getMyValidator.Validate(new GetMyConferencesQuery(Status: undefined)).IsValid.Should().BeFalse();
    }
}
