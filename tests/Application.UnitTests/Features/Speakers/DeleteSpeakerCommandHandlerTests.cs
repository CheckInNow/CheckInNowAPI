using Application.Abstractions.Identity;
using Application.Features.Speakers.Delete;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.Sessions.SessionTestData;

namespace Application.UnitTests.Features.Speakers;

public sealed class DeleteSpeakerCommandHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public DeleteSpeakerCommandHandlerTests()
    {
        _currentUser.UserId.Returns(OwnerId);
    }

    [Fact]
    public async Task Handle_Should_Soft_Delete_Speaker_Without_Sessions()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        var handler = new DeleteSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteSpeakerCommand(conference.Id, speaker.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        speaker.DeletedAt.Should().NotBeNull();
        dbContext.Speakers.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_Speaker_Has_Active_Sessions()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        await SeedSessionAsync(dbContext, conference, room, speaker, At(10), At(11));
        var handler = new DeleteSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteSpeakerCommand(conference.Id, speaker.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Speaker.HasSessions");
        speaker.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_Ignore_Deleted_Sessions()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        var session = await SeedSessionAsync(dbContext, conference, room, speaker, At(10), At(11));
        session.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new DeleteSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteSpeakerCommand(conference.Id, speaker.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        speaker.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Not_The_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new DeleteSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteSpeakerCommand(conference.Id, speaker.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        speaker.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Speaker_Is_Already_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        speaker.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new DeleteSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteSpeakerCommand(conference.Id, speaker.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Speaker_Belongs_To_Another_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var other = await SeedConferenceAsync(dbContext);
        var foreignSpeaker = await SeedSpeakerAsync(dbContext, other.Id);
        var handler = new DeleteSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteSpeakerCommand(conference.Id, foreignSpeaker.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        foreignSpeaker.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new DeleteSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteSpeakerCommand(conference.Id, speaker.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }
}
