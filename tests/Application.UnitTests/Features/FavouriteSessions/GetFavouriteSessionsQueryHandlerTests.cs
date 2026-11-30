using Application.Abstractions.Identity;
using Application.Features.FavouriteSessions.Get;
using Application.UnitTests.Features.Registrations;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.FavouriteSessions.FavouriteSessionTestData;

namespace Application.UnitTests.Features.FavouriteSessions;

public sealed class GetFavouriteSessionsQueryHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    [Fact]
    public async Task Handle_Should_Return_Only_Favourites_Of_Current_User_In_The_Conference_Ordered_By_Start_Time()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var start = scenario.Conference.StartDate;
        var later = await SeedSessionAsync(dbContext, scenario.Conference, start.AddHours(5), start.AddHours(6), "Later");
        var earlier = await SeedSessionAsync(dbContext, scenario.Conference, start.AddHours(3), start.AddHours(4), "Earlier");
        var notFavourite = await SeedSessionAsync(dbContext, scenario.Conference, start.AddHours(7), start.AddHours(8), "Not favourite");
        var otherUser = await RegistrationTestData.SeedUserAsync(dbContext);
        var otherConference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        var otherConferenceSession = await SeedSessionAsync(dbContext, otherConference, otherConference.StartDate.AddHours(1), otherConference.StartDate.AddHours(2), "Other conference");

        await SeedFavouriteAsync(dbContext, scenario.User.Id, later.Id);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, earlier.Id);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, otherConferenceSession.Id);
        await SeedFavouriteAsync(dbContext, otherUser.Id, notFavourite.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(i => i.Title).Should().Equal("Earlier", "Later");
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_Should_Map_Session_Room_And_Speaker()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id), TestContext.Current.CancellationToken);

        // Assert
        var item = result.Value!.Items.Should().ContainSingle().Subject;
        item.Id.Should().Be(scenario.Session.Id);
        item.Title.Should().Be(scenario.Session.Title);
        item.StartTime.Should().Be(scenario.Session.StartTime);
        item.EndTime.Should().Be(scenario.Session.EndTime);
        item.RoomId.Should().Be(scenario.Session.RoomId);
        item.RoomName.Should().NotBeNullOrEmpty();
        item.SpeakerId.Should().Be(scenario.Session.SpeakerId);
        item.SpeakerName.Should().Be("Jan Kowalski");
    }

    [Fact]
    public async Task Handle_Should_Not_Return_Deleted_Sessions()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var start = scenario.Conference.StartDate;
        var deleted = await SeedSessionAsync(dbContext, scenario.Conference, start.AddHours(3), start.AddHours(4), "Deleted");
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, deleted.Id);
        deleted.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(i => i.Id).Should().Equal(scenario.Session.Id);
        result.Value.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_Should_Return_Requested_Page()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var start = scenario.Conference.StartDate;
        var second = await SeedSessionAsync(dbContext, scenario.Conference, start.AddHours(3), start.AddHours(4), "Second");
        var third = await SeedSessionAsync(dbContext, scenario.Conference, start.AddHours(5), start.AddHours(6), "Third");
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, second.Id);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, third.Id);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id, Page: 2, PageSize: 2), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(i => i.Title).Should().Equal("Third");
        result.Value.TotalCount.Should().Be(3);
        result.Value.HasPreviousPage.Should().BeTrue();
        result.Value.HasNextPage.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_Should_Return_Empty_Page_When_Plan_Is_Empty()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_Should_Return_Plan_Of_Conference_That_Has_Already_Ended()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        await SeedFavouriteAsync(dbContext, scenario.User.Id, scenario.Session.Id);
        scenario.Conference.StartDate = DateTimeOffset.UtcNow.AddDays(-3);
        scenario.Conference.EndDate = DateTimeOffset.UtcNow.AddDays(-2);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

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
        scenario.Conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(scenario.User.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_User_Is_Not_Registered()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        var notRegistered = await RegistrationTestData.SeedUserAsync(dbContext);
        _currentUser.UserId.Returns(notRegistered.Id);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Code.Should().Be("FavouriteSession.NotRegistered");
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Unknown()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var scenario = await SeedRegisteredUserWithSessionAsync(dbContext);
        _currentUser.UserId.Returns((Guid?)null);
        var handler = new GetFavouriteSessionsQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetFavouriteSessionsQuery(scenario.Conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }
}
