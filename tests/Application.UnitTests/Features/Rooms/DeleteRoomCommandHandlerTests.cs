using Application.Abstractions.Identity;
using Application.Features.Rooms.Delete;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.Sessions.SessionTestData;

namespace Application.UnitTests.Features.Rooms;

public sealed class DeleteRoomCommandHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public DeleteRoomCommandHandlerTests()
    {
        _currentUser.UserId.Returns(OwnerId);
    }

    [Fact]
    public async Task Handle_Should_Soft_Delete_Room_Without_Sessions()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var handler = new DeleteRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteRoomCommand(conference.Id, room.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        room.DeletedAt.Should().NotBeNull();
        dbContext.Rooms.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_Room_Has_Active_Sessions()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        await SeedSessionAsync(dbContext, conference, room, speaker, At(10), At(11));
        var handler = new DeleteRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteRoomCommand(conference.Id, room.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Room.HasSessions");
        room.DeletedAt.Should().BeNull();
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
        var handler = new DeleteRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteRoomCommand(conference.Id, room.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        room.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Not_The_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new DeleteRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteRoomCommand(conference.Id, room.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        room.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Room_Is_Already_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        room.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new DeleteRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteRoomCommand(conference.Id, room.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Room_Belongs_To_Another_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var other = await SeedConferenceAsync(dbContext);
        var foreignRoom = await SeedRoomAsync(dbContext, other.Id);
        var handler = new DeleteRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteRoomCommand(conference.Id, foreignRoom.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        foreignRoom.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new DeleteRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new DeleteRoomCommand(conference.Id, room.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }
}
