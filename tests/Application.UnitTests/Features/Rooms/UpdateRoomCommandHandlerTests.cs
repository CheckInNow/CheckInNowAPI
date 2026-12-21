using Application.Abstractions.Identity;
using Application.Features.Rooms.Update;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.Sessions.SessionTestData;

namespace Application.UnitTests.Features.Rooms;

public sealed class UpdateRoomCommandHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public UpdateRoomCommandHandlerTests()
    {
        _currentUser.UserId.Returns(OwnerId);
    }

    [Fact]
    public async Task Handle_Should_Update_Only_Provided_Fields()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        room.Capacity = 50;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, room.Id, "Room B", null), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        room.Name.Should().Be("Room B");
        room.Capacity.Should().Be(50);
    }

    [Fact]
    public async Task Handle_Should_Update_Capacity()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, room.Id, null, 120), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        room.Name.Should().Be("Room A");
        room.Capacity.Should().Be(120);
    }

    [Fact]
    public async Task Handle_Should_Allow_Keeping_The_Same_Name()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, room.Id, "Room A", 10), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        room.Capacity.Should().Be(10);
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_Name_Is_Taken_In_The_Same_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        await SeedRoomAsync(dbContext, conference.Id, "Room B");
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, room.Id, "Room B", null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Room.NameTaken");
        room.Name.Should().Be("Room A");
    }

    [Fact]
    public async Task Handle_Should_Allow_Name_Of_A_Deleted_Room()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var deleted = await SeedRoomAsync(dbContext, conference.Id, "Room B");
        deleted.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, room.Id, "Room B", null), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        room.Name.Should().Be("Room B");
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Not_The_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, room.Id, "Room B", null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        room.Name.Should().Be("Room A");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Room_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, Guid.NewGuid(), "Room B", null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Room.NotFound");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Room_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        room.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, room.Id, "Room B", null), TestContext.Current.CancellationToken);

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
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, foreignRoom.Id, "Room B", null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        foreignRoom.Name.Should().Be("Room A");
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
        var handler = new UpdateRoomCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new UpdateRoomCommand(conference.Id, room.Id, "Room B", null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }
}
