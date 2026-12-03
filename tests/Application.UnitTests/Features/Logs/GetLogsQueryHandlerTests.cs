using Application.Abstractions.Logs;
using Application.Features.Logs.Get;
using Domain.Common;
using FluentAssertions;
using NSubstitute;

namespace Application.UnitTests.Features.Logs;

public sealed class GetLogsQueryHandlerTests
{
    private readonly ILogReader logReader = Substitute.For<ILogReader>();
    private readonly GetLogsQueryHandler handler;

    public GetLogsQueryHandlerTests()
    {
        logReader.ReadAsync(Arg.Any<LogSearch>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyList<LogEntry>>([]));
        handler = new GetLogsQueryHandler(logReader);
    }

    [Fact]
    public async Task Handle_Should_Default_To_Last_Hour()
    {
        // Arrange
        var before = DateTimeOffset.UtcNow;

        // Act
        await handler.Handle(new GetLogsQuery(), TestContext.Current.CancellationToken);

        // Assert
        var search = (LogSearch)logReader.ReceivedCalls().Single().GetArguments()[0]!;
        search.To.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTimeOffset.UtcNow);
        (search.To - search.From).Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task Handle_Should_Use_Provided_Range_And_Limit()
    {
        // Arrange
        var from = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
        var to = new DateTimeOffset(2026, 12, 1, 9, 30, 0, TimeSpan.Zero);

        // Act
        await handler.Handle(new GetLogsQuery(from, to, Limit: 25), TestContext.Current.CancellationToken);

        // Assert
        await logReader.Received(1).ReadAsync(
            Arg.Is<LogSearch>(s => s.From == from && s.To == to && s.Limit == 25),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Default_From_To_One_Hour_Before_Provided_To()
    {
        // Arrange
        var to = new DateTimeOffset(2026, 12, 1, 9, 30, 0, TimeSpan.Zero);

        // Act
        await handler.Handle(new GetLogsQuery(To: to), TestContext.Current.CancellationToken);

        // Assert
        await logReader.Received(1).ReadAsync(
            Arg.Is<LogSearch>(s => s.To == to && s.From == to.AddHours(-1)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Lowercase_Level()
    {
        // Act
        await handler.Handle(new GetLogsQuery(Level: "ERROR"), TestContext.Current.CancellationToken);

        // Assert
        await logReader.Received(1).ReadAsync(
            Arg.Is<LogSearch>(s => s.Level == "error"),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_Should_Ignore_Blank_Search(string? search)
    {
        // Act
        await handler.Handle(new GetLogsQuery(Search: search), TestContext.Current.CancellationToken);

        // Assert
        await logReader.Received(1).ReadAsync(
            Arg.Is<LogSearch>(s => s.Search == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Trim_Search()
    {
        // Act
        await handler.Handle(new GetLogsQuery(Search: "  timeout  "), TestContext.Current.CancellationToken);

        // Assert
        await logReader.Received(1).ReadAsync(
            Arg.Is<LogSearch>(s => s.Search == "timeout"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Return_Entries_From_Reader()
    {
        // Arrange
        var entry = new LogEntry(DateTimeOffset.UtcNow, "error", "Failed", "Api.Handler", null);
        logReader.ReadAsync(Arg.Any<LogSearch>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success<IReadOnlyList<LogEntry>>([entry]));

        // Act
        var result = await handler.Handle(new GetLogsQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Equal(entry);
    }

    [Fact]
    public async Task Handle_Should_Return_Failure_From_Reader()
    {
        // Arrange
        var error = Error.Unavailable("Logs.Unavailable", "Logs are temporarily unavailable.");
        logReader.ReadAsync(Arg.Any<LogSearch>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlyList<LogEntry>>(error));

        // Act
        var result = await handler.Handle(new GetLogsQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
    }
}
