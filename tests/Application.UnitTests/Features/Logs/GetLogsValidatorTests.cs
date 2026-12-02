using Application.Features.Logs.Get;
using FluentAssertions;

namespace Application.UnitTests.Features.Logs;

public sealed class GetLogsValidatorTests
{
    private readonly GetLogsValidator validator = new();

    [Fact]
    public void Validate_Should_Pass_For_Defaults()
    {
        // Act
        var result = validator.Validate(new GetLogsQuery());

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(501)]
    public void Validate_Should_Fail_For_Limit_Out_Of_Range(int limit)
    {
        // Act
        var result = validator.Validate(new GetLogsQuery(Limit: limit));

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(500)]
    public void Validate_Should_Pass_For_Limit_Boundaries(int limit)
    {
        // Act
        var result = validator.Validate(new GetLogsQuery(Limit: limit));

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("error")]
    [InlineData("ERROR")]
    [InlineData("warn")]
    [InlineData("fatal")]
    public void Validate_Should_Pass_For_Known_Levels(string level)
    {
        // Act
        var result = validator.Validate(new GetLogsQuery(Level: level));

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_Should_Fail_For_Unknown_Level()
    {
        // Act
        var result = validator.Validate(new GetLogsQuery(Level: "loud"));

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Fail_For_Too_Long_Search()
    {
        // Act
        var result = validator.Validate(new GetLogsQuery(Search: new string('a', 257)));

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("a`b")]
    [InlineData("line\nbreak")]
    [InlineData("tab\there")]
    public void Validate_Should_Fail_For_Search_With_Backtick_Or_Control_Characters(string search)
    {
        // Act
        var result = validator.Validate(new GetLogsQuery(Search: search));

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Pass_For_Search_With_Quotes_And_Backslashes()
    {
        // Act
        var result = validator.Validate(new GetLogsQuery(Search: """say "hi" \ now"""));

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_Should_Fail_When_From_Is_Not_Before_To()
    {
        // Arrange
        var moment = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

        // Act
        var result = validator.Validate(new GetLogsQuery(moment, moment));

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Fail_When_Range_Exceeds_Seven_Days()
    {
        // Arrange
        var to = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

        // Act
        var result = validator.Validate(new GetLogsQuery(to.AddDays(-8), to));

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Fail_When_Only_From_Is_Too_Old()
    {
        // Act
        var result = validator.Validate(new GetLogsQuery(From: DateTimeOffset.UtcNow.AddDays(-8)));

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Should_Pass_For_Range_Of_Exactly_Seven_Days()
    {
        // Arrange
        var to = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

        // Act
        var result = validator.Validate(new GetLogsQuery(to.AddDays(-7), to));

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
