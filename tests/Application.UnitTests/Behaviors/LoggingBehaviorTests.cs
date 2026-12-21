using Application.Abstractions.Identity;
using Application.Behaviors;
using Domain.Common;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace Application.UnitTests.Behaviors;

public sealed class LoggingBehaviorTests
{
    private sealed record TestRequest : IRequest<Result>;

    private readonly CapturingLogger<LoggingBehavior<TestRequest, Result>> _logger = new();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly LoggingBehavior<TestRequest, Result> _behavior;

    public LoggingBehaviorTests()
    {
        _behavior = new LoggingBehavior<TestRequest, Result>(_logger, _currentUser);
    }

    private Task<Result> Handle(Result response) =>
        _behavior.Handle(new TestRequest(), _ => Task.FromResult(response), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Handle_Should_Not_Log_When_Result_Is_Success()
    {
        // Act
        var result = await Handle(Result.Success());

        // Assert
        result.IsSuccess.Should().BeTrue();
        _logger.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Log_Warning_With_Request_User_And_Error_For_Business_Error()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _currentUser.UserId.Returns(userId);

        // Act
        var result = await Handle(Result.Failure(Error.NotFound("Conference.NotFound", "Not found.")));

        // Assert
        result.IsFailure.Should().BeTrue();
        var entry = _logger.Entries.Should().ContainSingle().Subject;
        entry.Level.Should().Be(LogLevel.Warning);
        entry.Message.Should().Contain(nameof(TestRequest))
            .And.Contain(userId.ToString())
            .And.Contain("Conference.NotFound");
    }

    [Fact]
    public async Task Handle_Should_Log_Error_For_Failure()
    {
        // Arrange
        _currentUser.UserId.Returns(Guid.NewGuid());

        // Act
        await Handle(Result.Failure(Error.Failure("User.UpdateFailed", "Update failed.")));

        // Assert
        _logger.Entries.Should().ContainSingle().Which.Level.Should().Be(LogLevel.Error);
    }

    [Fact]
    public async Task Handle_Should_Log_Unknown_User_For_Anonymous_Request()
    {
        // Arrange
        _currentUser.UserId.Returns((Guid?)null);

        // Act
        await Handle(Result.Failure(Error.Validation("Auth.InvalidCredentials", "Invalid email or password.")));

        // Assert
        _logger.Entries.Should().ContainSingle().Which.Message.Should().Contain("unknown");
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception)));
    }
}
