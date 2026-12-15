using Application.Abstractions.Identity;
using Application.Features.SessionRatings.Get;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.SessionRatings.SessionRatingTestData;

namespace Application.UnitTests.Features.SessionRatings;

public sealed class GetSessionRatingQueryHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    [Fact]
    public async Task Handle_Should_Return_Rating_Of_Current_User()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        await SeedRatingAsync(dbContext, scenario.Registration.Id, scenario.Session.Id, 4);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetSessionRatingQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetSessionRatingQuery(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result!.Value.SessionId.Should().Be(scenario.Session.Id);
        result.Value.Value.Should().Be(4);
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Unknown()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        _currentUser.UserId.Returns((Guid?)null);
        var handler = new GetSessionRatingQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetSessionRatingQuery(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Only_Another_User_Rated_Session()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedAttendedEndedSessionAsync(dbContext);
        var otherRegistration = await SeedOtherAttendeeAsync(dbContext, scenario);
        await SeedRatingAsync(dbContext, otherRegistration.Id, scenario.Session.Id, 2);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetSessionRatingQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetSessionRatingQuery(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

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
        await SeedRatingAsync(dbContext, scenario.Registration.Id, scenario.Session.Id, 4);
        scenario.Conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetSessionRatingQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetSessionRatingQuery(scenario.Conference.Id, scenario.Session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }
}
