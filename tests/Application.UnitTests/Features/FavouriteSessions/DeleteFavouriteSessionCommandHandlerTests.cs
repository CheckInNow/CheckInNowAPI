using Application.Abstractions.Identity;
using Application.Features.FavouriteSessions.Delete;
using Application.UnitTests.Features.Registrations;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.FavouriteSessions.FavouriteSessionTestData;

namespace Application.UnitTests.Features.FavouriteSessions;

public sealed class DeleteFavouriteSessionCommandHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    [Fact]
    public async Task Handle_Should_Remove_Favourite_Of_Current_User()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Not_Remove_Favourite_Of_Another_User()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var otherUser = await RegistrationTestData.SeedUserAsync(dbContext);
        await RegistrationTestData.SeedRegistrationAsync(dbContext, scenario.Conference.Id, otherUser.Id);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        await SeedFavouriteAsync(dbContext, otherUser.Id, scenario.Session.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().ContainSingle(f => f.UserId == otherUser.Id);
    }

    [Fact]
    public async Task Handle_Should_Not_Remove_Other_Favourites_Of_Current_User()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var otherSession = await SeedSessionAsync(dbContext, scenario.Conference, scenario.Conference.StartDate.AddHours(3), scenario.Conference.StartDate.AddHours(4));
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, otherSession.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().ContainSingle(f => f.SessionId == otherSession.Id);
    }

    [Fact]
    public async Task Handle_Should_Succeed_When_Session_Is_Not_In_The_Plan()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Should_Be_Idempotent_When_Called_Twice()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);
        var command = new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id);

        // Act
        var first = await handler.Handle(command, TestContext.Current.CancellationToken);
        var second = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Remove_Favourite_Of_Session_That_Already_Ended()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var endedSession = await SeedSessionAsync(dbContext, scenario.Conference, DateTimeOffset.UtcNow.AddHours(-3), DateTimeOffset.UtcNow.AddHours(-2));
        await SeedFavouriteAsync(dbContext, scenario.User.Id, endedSession.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, endedSession.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Not_Touch_Favourite_Of_Deleted_Session()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        scenario.Session.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_Should_Not_Remove_Favourite_When_Session_Belongs_To_Another_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var otherConference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        await RegistrationTestData.SeedRegistrationAsync(dbContext, otherConference.Id, scenario.User.Id);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(otherConference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.FavouriteSessions.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(Guid.NewGuid(), scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Conference.NotFound");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        scenario.Conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        dbContext.FavouriteSessions.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_User_Is_Not_Registered()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var notRegistered = await RegistrationTestData.SeedUserAsync(dbContext);
        await SeedFavouriteAsync(dbContext, notRegistered.Id, scenario.Session.Id);
        _currentUser.UserId.Returns(notRegistered.Id);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Code.Should().Be("FavouriteSession.NotRegistered");
        dbContext.FavouriteSessions.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Unknown()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns((Guid?)null);
        var handler = new DeleteFavouriteSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteFavouriteSessionCommand(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }
}
