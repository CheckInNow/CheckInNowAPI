using Application.Abstractions.Identity;
using Application.Features.Conferences;
using Application.Features.Conferences.GetStaffed;
using Domain.Common;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace Application.UnitTests.Features.Conferences;

public sealed class GetStaffedConferencesQueryHandlerTests
{
    private static readonly Guid StaffId = Guid.NewGuid();

    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public GetStaffedConferencesQueryHandlerTests()
    {
        _currentUser.UserId.Returns(StaffId);
    }

    [Fact]
    public async Task Handle_Should_Return_Only_Conferences_Where_User_Is_Door_Staff_Ordered_By_Start_Date()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var later = await SeedConferenceAsync(dbContext, "Later", StartInDays(20));
        var earlier = await SeedConferenceAsync(dbContext, "Earlier", StartInDays(10));
        var foreign = await SeedConferenceAsync(dbContext, "Foreign", StartInDays(5));
        await SeedDoorStaffAsync(dbContext, later.Id, StaffId);
        await SeedDoorStaffAsync(dbContext, earlier.Id, StaffId);
        await SeedDoorStaffAsync(dbContext, foreign.Id, Guid.NewGuid());
        var handler = new GetStaffedConferencesQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetStaffedConferencesQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(c => c.Name).Should().Equal("Earlier", "Later");
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_Should_Not_Return_Deleted_Conferences()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, "Deleted", StartInDays(10));
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await SeedDoorStaffAsync(dbContext, conference.Id, StaffId);
        var handler = new GetStaffedConferencesQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetStaffedConferencesQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Filter_By_Status()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var upcoming = await SeedConferenceAsync(dbContext, "Upcoming", StartInDays(10));
        var past = await SeedConferenceAsync(dbContext, "Past", StartInDays(-10));
        await SeedDoorStaffAsync(dbContext, upcoming.Id, StaffId);
        await SeedDoorStaffAsync(dbContext, past.Id, StaffId);
        var handler = new GetStaffedConferencesQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(
            new GetStaffedConferencesQuery(Status: ConferenceStatusFilter.Upcoming), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(c => c.Name).Should().Equal("Upcoming");
    }

    [Fact]
    public async Task Handle_Should_Return_Empty_List_When_User_Is_Not_Door_Staff_Anywhere()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        await SeedConferenceAsync(dbContext, "Conf", StartInDays(10));
        var handler = new GetStaffedConferencesQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetStaffedConferencesQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_User_Is_Not_Authenticated()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        _currentUser.UserId.ReturnsNull();
        var handler = new GetStaffedConferencesQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetStaffedConferencesQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }

    private static DateTimeOffset StartInDays(int days) => DateTimeOffset.UtcNow.AddDays(days);

    private static async Task<Conference> SeedConferenceAsync(AppDbContext dbContext, string name, DateTimeOffset startDate)
    {
        var conference = new Conference
        {
            Name = name,
            Description = "Description",
            StartDate = startDate,
            EndDate = startDate.AddHours(8),
            Location = "Legnica",
            ParticipantLimit = 100,
            OrganizerId = Guid.NewGuid()
        };
        dbContext.Conferences.Add(conference);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return conference;
    }

    private static async Task SeedDoorStaffAsync(AppDbContext dbContext, Guid conferenceId, Guid userId)
    {
        dbContext.ConferenceDoorStaff.Add(new ConferenceDoorStaff { ConferenceId = conferenceId, UserId = userId });
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
