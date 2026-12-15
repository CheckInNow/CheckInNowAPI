using Application.Abstractions.Identity;
using Application.Features.SessionRatings.Rate;
using Application.UnitTests.Features.FavouriteSessions;
using Application.UnitTests.Features.Registrations;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.SessionRatings.SessionRatingTestData;

namespace Application.UnitTests.Features.SessionRatings;

public sealed class RateSessionCommandHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    [Fact]
    public async Task Handle_Should_Create_Rating_For_Attended_Ended_Session()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, scenario.Session.Id, 4), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Value.Should().Be(4);
        var rating = dbContext.SessionRatings.Should().ContainSingle().Subject;
        rating.RegistrationId.Should().Be(scenario.Registration.Id);
        rating.SessionId.Should().Be(scenario.Session.Id);
        rating.Value.Should().Be(4);
    }

    [Fact]
    public async Task Handle_Should_Replace_Existing_Rating_Of_Current_User()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        await SeedRatingAsync(dbContext, scenario.Registration.Id, scenario.Session.Id, 3);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, scenario.Session.Id, 5), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.SessionRatings.Should().ContainSingle().Which.Value.Should().Be(5);
    }

    [Fact]
    public async Task Handle_Should_Not_Change_Rating_Of_Another_User()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        var otherRegistration = await SeedOtherAttendeeAsync(dbContext, scenario);
        await SeedRatingAsync(dbContext, otherRegistration.Id, scenario.Session.Id, 2);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, scenario.Session.Id, 5), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.SessionRatings.Should().HaveCount(2);
        dbContext.SessionRatings.Single(r => r.RegistrationId == otherRegistration.Id).Value.Should().Be(2);
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Unknown()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        _currentUser.UserId.Returns((Guid?)null);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, scenario.Session.Id, 4), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Session_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, Guid.NewGuid(), 4), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        scenario.Conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, scenario.Session.Id, 4), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        dbContext.SessionRatings.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_User_Is_Not_Registered()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        var stranger = await RegistrationTestData.SeedUserAsync(dbContext);
        _currentUser.UserId.Returns(stranger.Id);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, scenario.Session.Id, 4), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        dbContext.SessionRatings.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_User_Has_No_Session_CheckIn()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext, withCheckIn: false);
        await SeedOtherAttendeeAsync(dbContext, scenario);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, scenario.Session.Id, 4), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        dbContext.SessionRatings.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_Session_Has_Not_Ended()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        var runningSession = await FavouriteSessionTestData.SeedSessionAsync(dbContext, scenario.Conference, DateTimeOffset.UtcNow.AddMinutes(-30), DateTimeOffset.UtcNow.AddMinutes(30));
        await SeedCheckInAsync(dbContext, scenario.Registration.Id, runningSession.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new RateSessionCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new RateSessionCommand(scenario.Conference.Id, runningSession.Id, 4), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        dbContext.SessionRatings.Should().BeEmpty();
    }
}
