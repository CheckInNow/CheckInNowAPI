using Application.Features.Conferences;
using Application.Features.Conferences.GetAll;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;

namespace Application.UnitTests.Features.Conferences;

public sealed class GetAllConferencesQueryHandlerTests
{
    [Fact]
    public async Task Handle_Should_Return_All_Active_Conferences_When_Status_Is_Not_Specified()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        await SeedConferenceAsync(dbContext, "Past", StartInDays(-10));
        await SeedConferenceAsync(dbContext, "Future", StartInDays(5));
        await SeedConferenceAsync(dbContext, "Deleted", StartInDays(6), deleted: true);
        var handler = new GetAllConferencesQueryHandler(dbContext, new TestCacheService());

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
        await SeedConferenceAsync(dbContext, "Past", StartInDays(-10));
        await SeedConferenceAsync(dbContext, "Later", StartInDays(10));
        await SeedConferenceAsync(dbContext, "Ongoing", StartInDays(-0.5));
        await SeedConferenceAsync(dbContext, "Sooner", StartInDays(5));
        await SeedConferenceAsync(dbContext, "DeletedFuture", StartInDays(7), deleted: true);
        var handler = new GetAllConferencesQueryHandler(dbContext, new TestCacheService());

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
        await SeedConferenceAsync(dbContext, "OlderPast", StartInDays(-10));
        await SeedConferenceAsync(dbContext, "RecentPast", StartInDays(-5));
        await SeedConferenceAsync(dbContext, "Ongoing", StartInDays(-0.5));
        await SeedConferenceAsync(dbContext, "Future", StartInDays(5));
        await SeedConferenceAsync(dbContext, "DeletedPast", StartInDays(-7), deleted: true);
        var handler = new GetAllConferencesQueryHandler(dbContext, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new GetAllConferencesQuery(Status: ConferenceStatusFilter.Past), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(c => c.Name).Should().Equal("RecentPast", "OlderPast");
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_Should_Return_Requested_Page_Of_Filtered_Conferences()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        await SeedConferenceAsync(dbContext, "Future1", StartInDays(5));
        await SeedConferenceAsync(dbContext, "Future2", StartInDays(6));
        await SeedConferenceAsync(dbContext, "Future3", StartInDays(7));
        await SeedConferenceAsync(dbContext, "Past", StartInDays(-10));
        var handler = new GetAllConferencesQueryHandler(dbContext, new TestCacheService());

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

    [Theory]
    [InlineData("dotnet")]
    [InlineData("DOTNET DAYS")]
    [InlineData("wroc")]
    public async Task Handle_Should_Search_By_Name_Or_Location_Ignoring_Case(string search)
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        dbContext.Conferences.AddRange(
            new Conference
            {
                Name = "DotNet Days",
                Description = "Description",
                StartDate = StartInDays(10),
                EndDate = StartInDays(11),
                Location = "Wrocław",
                ParticipantLimit = 100,
                OrganizerId = Guid.NewGuid()
            },
            new Conference
            {
                Name = "Frontend Day",
                Description = "Description",
                StartDate = StartInDays(10),
                EndDate = StartInDays(11),
                Location = "Legnica",
                ParticipantLimit = 100,
                OrganizerId = Guid.NewGuid()
            });
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new GetAllConferencesQueryHandler(dbContext, new TestCacheService());

        // Act
        var result = await handler.Handle(new GetAllConferencesQuery(Search: search), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Select(c => c.Name).Should().Equal("DotNet Days");
        result.Value.TotalCount.Should().Be(1);
    }

    private static DateTimeOffset StartInDays(double days) => DateTimeOffset.UtcNow.AddDays(days);

    private static async Task SeedConferenceAsync(
        AppDbContext dbContext, string name, DateTimeOffset startDate, bool deleted = false)
    {
        dbContext.Conferences.Add(new Conference
        {
            Name = name,
            Description = "Description",
            StartDate = startDate,
            EndDate = startDate.AddDays(1),
            Location = "Legnica",
            ParticipantLimit = 100,
            OrganizerId = Guid.NewGuid(),
            DeletedAt = deleted ? DateTimeOffset.UtcNow : null
        });
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
