using Application.Abstractions.Identity;
using Application.Features.Conferences.GetStatistics;
using Application.UnitTests.Features.FavouriteSessions;
using Application.UnitTests.Features.Registrations;
using Application.UnitTests.Features.SessionRatings;
using Domain.Common;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using NSubstitute;

namespace Application.UnitTests.Features.Conferences;

public sealed class GetConferenceStatisticsQueryHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    [Fact]
    public async Task Handle_Should_Return_Statistics_For_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        var ratedSession = await FavouriteSessionTestData.SeedSessionAsync(dbContext, conference, conference.StartDate.AddHours(1), conference.StartDate.AddHours(2), "Rated");
        var unratedSession = await FavouriteSessionTestData.SeedSessionAsync(dbContext, conference, conference.StartDate.AddHours(3), conference.StartDate.AddHours(4), "Unrated");
        var first = await SeedRegistrationAsync(dbContext, conference.Id);
        var second = await SeedRegistrationAsync(dbContext, conference.Id);
        await SeedRegistrationAsync(dbContext, conference.Id);
        await SeedRegistrationAsync(dbContext, conference.Id);
        await SeedConferenceCheckInAsync(dbContext, first.Id);
        await SeedConferenceCheckInAsync(dbContext, second.Id);
        await SessionRatingTestData.SeedCheckInAsync(dbContext, first.Id, ratedSession.Id);
        await SessionRatingTestData.SeedCheckInAsync(dbContext, second.Id, ratedSession.Id);
        await SessionRatingTestData.SeedCheckInAsync(dbContext, first.Id, unratedSession.Id);
        await SessionRatingTestData.SeedRatingAsync(dbContext, first.Id, ratedSession.Id, 4);
        await SessionRatingTestData.SeedRatingAsync(dbContext, second.Id, ratedSession.Id, 5);
        _currentUser.UserId.Returns(RegistrationTestData.OrganizerId);
        var handler = new GetConferenceStatisticsQueryHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new GetConferenceStatisticsQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.RegistrationsCount.Should().Be(4);
        result.Value.CheckedInCount.Should().Be(2);
        result.Value.AttendancePercentage.Should().Be(50);
        result.Value.Sessions.Should().HaveCount(2);

        var rated = result.Value.Sessions[0];
        rated.SessionId.Should().Be(ratedSession.Id);
        rated.CheckedInCount.Should().Be(2);
        rated.AttendancePercentage.Should().Be(100);
        rated.AverageRating.Should().Be(4.5);
        rated.RatingsCount.Should().Be(2);

        var unrated = result.Value.Sessions[1];
        unrated.SessionId.Should().Be(unratedSession.Id);
        unrated.CheckedInCount.Should().Be(1);
        unrated.AttendancePercentage.Should().Be(50);
        unrated.AverageRating.Should().BeNull();
        unrated.RatingsCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_Should_Return_Zero_Percentages_When_Conference_Has_No_Registrations()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        await FavouriteSessionTestData.SeedSessionAsync(dbContext, conference, conference.StartDate.AddHours(1), conference.StartDate.AddHours(2));
        _currentUser.UserId.Returns(RegistrationTestData.OrganizerId);
        var handler = new GetConferenceStatisticsQueryHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new GetConferenceStatisticsQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.RegistrationsCount.Should().Be(0);
        result.Value.AttendancePercentage.Should().Be(0);
        result.Value.Sessions.Should().ContainSingle().Which.AttendancePercentage.Should().Be(0);
    }

    [Fact]
    public async Task Handle_Should_Not_Include_Deleted_Sessions()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        var activeSession = await FavouriteSessionTestData.SeedSessionAsync(dbContext, conference, conference.StartDate.AddHours(1), conference.StartDate.AddHours(2));
        var deletedSession = await FavouriteSessionTestData.SeedSessionAsync(dbContext, conference, conference.StartDate.AddHours(3), conference.StartDate.AddHours(4));
        deletedSession.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(RegistrationTestData.OrganizerId);
        var handler = new GetConferenceStatisticsQueryHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new GetConferenceStatisticsQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Sessions.Should().ContainSingle().Which.SessionId.Should().Be(activeSession.Id);
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_User_Is_Not_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new GetConferenceStatisticsQueryHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new GetConferenceStatisticsQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        _currentUser.UserId.Returns(RegistrationTestData.OrganizerId);
        var handler = new GetConferenceStatisticsQueryHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new GetConferenceStatisticsQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _currentUser.UserId.Returns(RegistrationTestData.OrganizerId);
        var handler = new GetConferenceStatisticsQueryHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(new GetConferenceStatisticsQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    private static async Task<Registration> SeedRegistrationAsync(AppDbContext dbContext, Guid conferenceId)
    {
        var user = await RegistrationTestData.SeedUserAsync(dbContext);
        return await RegistrationTestData.SeedRegistrationAsync(dbContext, conferenceId, user.Id);
    }

    private static async Task SeedConferenceCheckInAsync(AppDbContext dbContext, Guid registrationId)
    {
        dbContext.ConferenceCheckIns.Add(new ConferenceCheckIn
        {
            RegistrationId = registrationId,
            CheckedInAt = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
