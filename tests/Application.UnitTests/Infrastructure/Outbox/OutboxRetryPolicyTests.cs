using FluentAssertions;
using Infrastructure.Outbox;

namespace Application.UnitTests.Infrastructure.Outbox;

public sealed class OutboxRetryPolicyTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 5)]
    [InlineData(3, 30)]
    [InlineData(4, 120)]
    public void GetDelay_Should_Return_Base_Delay_With_Up_To_20_Percent_Jitter(int attempts, int baseMinutes)
    {
        // Act
        var delay = OutboxRetryPolicy.GetDelay(attempts);

        // Assert
        delay.TotalMinutes.Should().BeInRange(baseMinutes * 0.8, baseMinutes * 1.2);
    }

    [Fact]
    public void GetDelay_Should_Use_Longest_Delay_After_Last_Step()
    {
        // Act
        var delay = OutboxRetryPolicy.GetDelay(attempts: 10);

        // Assert
        delay.TotalMinutes.Should().BeInRange(120 * 0.8, 120 * 1.2);
    }

    [Fact]
    public void GetDelay_Should_Spread_Retries_In_Time()
    {
        // Act
        var delays = Enumerable.Range(0, 20).Select(_ => OutboxRetryPolicy.GetDelay(attempts: 2)).ToList();

        // Assert
        delays.Distinct().Should().HaveCountGreaterThan(1);
    }
}
