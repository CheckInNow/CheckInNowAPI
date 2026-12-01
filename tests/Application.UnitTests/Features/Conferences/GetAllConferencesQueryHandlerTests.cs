using Application.Features.Conferences;
using Application.Features.Conferences.GetAll;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using NSubstitute;

namespace Application.UnitTests.Features.Conferences;

public sealed class GetAllConferencesQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2027, 5, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly TimeProvider _timeProvider = Substitute.For<TimeProvider>();

    public GetAllConferencesQueryHandlerTests()
    {
        _timeProvider.GetUtcNow().Returns(Now);
    }

    [Fact]
    public async Task Handle_Should_Return_All_Active_Conferences_When_Status_Is_Not_Specified()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        await SeedConferenceAsync(dbContext, "Past", StartAt(1));
        await SeedConferenceAsync(dbContext, "Future", StartAt(20));
        await SeedConferenceAsync(dbContext, "Deleted", StartAt(21), deleted: true);
        var handler = new GetAllConferencesQueryHandler(dbContext, _timeProvider);

        // Act
        var result = await handler.Handle(new GetAllConferencesQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(c => c.Name).Should().BeEquivalentTo("Past", "Future");
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_Should_Return_Upcoming_And_Ongoing_Conferences_Ordered_By_Start_Date_Ascending()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        await SeedConferenceAsync(dbContext, "Past", StartAt(1));
        await SeedConferenceAsync(dbContext, "Later", StartAt(25));
        await SeedConferenceAsync(dbContext, "Ongoing", StartAt(15));
        await SeedConferenceAsync(dbContext, "Sooner", StartAt(20));
        await SeedConferenceAsync(dbContext, "DeletedFuture", StartAt(22), deleted: true);
        var handler = new GetAllConferencesQueryHandler(dbContext, _timeProvider);

        // Act
        var result = await handler.Handle(
            new GetAllConferencesQuery(Status: ConferenceStatusFilter.Upcoming), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(c => c.Name).Should().Equal("Ongoing", "Sooner", "Later");
        result.Value.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Handle_Should_Return_Past_Conferences_Ordered_By_Start_Date_Descending()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        await SeedConferenceAsync(dbContext, "OlderPast", StartAt(1));
        await SeedConferenceAsync(dbContext, "RecentPast", StartAt(10));
        await SeedConferenceAsync(dbContext, "Ongoing", StartAt(15));
        await SeedConferenceAsync(dbContext, "Future", StartAt(20));
        await SeedConferenceAsync(dbContext, "DeletedPast", StartAt(5), deleted: true);
        var handler = new GetAllConferencesQueryHandler(dbContext, _timeProvider);

        // Act
        var result = await handler.Handle(
            new GetAllConferencesQuery(Status: ConferenceStatusFilter.Past), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(c => c.Name).Should().Equal("RecentPast", "OlderPast");
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_Should_Treat_Conference_Ending_Exactly_Now_As_Past()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        await SeedConferenceAsync(dbContext, "EndsNow", Now.AddDays(-1), endDate: Now);
        var handler = new GetAllConferencesQueryHandler(dbContext, _timeProvider);

        // Act
        var upcoming = await handler.Handle(
            new GetAllConferencesQuery(Status: ConferenceStatusFilter.Upcoming), TestContext.Current.CancellationToken);
        var past = await handler.Handle(
            new GetAllConferencesQuery(Status: ConferenceStatusFilter.Past), TestContext.Current.CancellationToken);

        // Assert
        upcoming.Value!.Items.Should().BeEmpty();
        past.Value!.Items.Select(c => c.Name).Should().Equal("EndsNow");
    }

    [Fact]
    public async Task Handle_Should_Return_Requested_Page_Of_Filtered_Conferences()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        await SeedConferenceAsync(dbContext, "Future1", StartAt(20));
        await SeedConferenceAsync(dbContext, "Future2", StartAt(21));
        await SeedConferenceAsync(dbContext, "Future3", StartAt(22));
        await SeedConferenceAsync(dbContext, "Past", StartAt(1));
        var handler = new GetAllConferencesQueryHandler(dbContext, _timeProvider);

        // Act
        var result = await handler.Handle(
            new GetAllConferencesQuery(Page: 2, PageSize: 2, Status: ConferenceStatusFilter.Upcoming),
            TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(c => c.Name).Should().Equal("Future3");
        result.Value.TotalCount.Should().Be(3);
        result.Value.HasPreviousPage.Should().BeTrue();
        result.Value.HasNextPage.Should().BeFalse();
    }

    private static DateTimeOffset StartAt(int day) => new(2027, 5, day, 9, 0, 0, TimeSpan.Zero);

    private static async Task SeedConferenceAsync(
        AppDbContext dbContext, string name, DateTimeOffset startDate, DateTimeOffset? endDate = null, bool deleted = false)
    {
        dbContext.Conferences.Add(new Conference
        {
            Name = name,
            Description = "Description",
            StartDate = startDate,
            EndDate = endDate ?? startDate.AddDays(1),
            Location = "Legnica",
            ParticipantLimit = 100,
            OrganizerId = Guid.NewGuid(),
            DeletedAt = deleted ? DateTimeOffset.UtcNow : null
        });
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
