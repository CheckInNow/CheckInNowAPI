using Application.Abstractions.Identity;
using Application.Features.FavouriteSessions.Add;
using Application.UnitTests.Features.Registrations;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.FavouriteSessions.FavouriteSessionTestData;

namespace Application.UnitTests.Features.FavouriteSessions;

public sealed class AddFavouriteSessionCommandHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    [Fact]
    public async Task Handle_Should_Add_Session_To_Favourites_Of_Current_User()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var favourite = dbContext.FavouriteSessions.Should().ContainSingle().Subject;
        favourite.UserId.Should().Be(scenario.User.Id);
        favourite.SessionId.Should().Be(scenario.Session.Id);
    }

    [Fact]
    public async Task Handle_Should_Be_Idempotent_When_Session_Is_Already_Favourite()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);
        var command = new AddFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id);

        // Act
        var first = await handler.Handle(command, TestContext.Current.CancellationToken);
        var second = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_Should_Succeed_For_Already_Favourite_Session_That_Has_Ended()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var endedSession = await SeedSessionAsync(dbContext, scenario.Conference, DateTimeOffset.UtcNow.AddHours(-3), DateTimeOffset.UtcNow.AddHours(-2));
        await SeedFavouriteAsync(dbContext, scenario.User.Id, endedSession.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, endedSession.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_Should_Add_Session_That_Is_Running_Now()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var runningSession = await SeedSessionAsync(dbContext, scenario.Conference, DateTimeOffset.UtcNow.AddMinutes(-30), DateTimeOffset.UtcNow.AddMinutes(30));
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, runningSession.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().ContainSingle(f => f.SessionId == runningSession.Id);
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_Session_Has_Already_Ended()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var endedSession = await SeedSessionAsync(dbContext, scenario.Conference, DateTimeOffset.UtcNow.AddHours(-3), DateTimeOffset.UtcNow.AddHours(-2));
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, endedSession.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Session.AlreadyEnded");
        dbContext.FavouriteSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Not_Change_Favourites_Of_Another_User()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var otherUser = await RegistrationTestData.SeedUserAsync(dbContext);
        await RegistrationTestData.SeedRegistrationAsync(dbContext, scenario.Conference.Id, otherUser.Id);
        await SeedFavouriteAsync(dbContext, otherUser.Id, scenario.Session.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().HaveCount(2);
        dbContext.FavouriteSessions.Should().ContainSingle(f => f.UserId == scenario.User.Id);
        dbContext.FavouriteSessions.Should().ContainSingle(f => f.UserId == otherUser.Id);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Session_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, Guid.NewGuid()), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Session.NotFound");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Session_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        scenario.Session.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        dbContext.FavouriteSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Session_Belongs_To_Another_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var otherConference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        await RegistrationTestData.SeedRegistrationAsync(dbContext, otherConference.Id, scenario.User.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(otherConference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        dbContext.FavouriteSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        scenario.Conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        dbContext.FavouriteSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_User_Is_Not_Registered()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var notRegistered = await RegistrationTestData.SeedUserAsync(dbContext);
        _currentUser.UserId.Returns(notRegistered.Id);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Code.Should().Be("FavouriteSession.NotRegistered");
        dbContext.FavouriteSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Unknown()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns((Guid?)null);
        var handler = new AddFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new AddFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }
}
